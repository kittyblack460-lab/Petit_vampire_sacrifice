using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Ce que montre une etudiante : peur quand un monstre approche, coup de coeur quand elle tombe sous le charme,
    /// envol pendant le sacrifice. Image seulement : ni sa position de jeu, ni sa vitesse, ni les regles ne changent.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private const float FearEnter = 5.2f;        // elle prend peur en dessous...
        private const float FearExit = 7.4f;         // ...et ne se calme qu'au-dela
        private const float FearScan = 0.10f;
        private const float FearMinHold = 0.9f;
        private const float FearRecoil = 0.34f;      // recul visible, en unites
        private const float FearRecoilTime = 0.54f;  // un tour d'animation
        private const float SwoonMaxLag = 3f;
        private const float GhostFrameTime = 0.11f;

        private sealed class GirlMood
        {
            public bool Seen, InLove, Drawn;
            public float Clock;          // rythme propre : elles ne respirent pas ensemble
            public float SwoonAt = -1f;  // temps ecoule depuis le coup de coeur, -1 = aucun
            public float FearUntil;      // renouvele tant que le danger est la
            public float FearFrom;
            public float CalmUntil;
            public float ThreatDist;
            public float ThreatX;
            public bool Afraid, LookLeft;
            public Vector2 Previous;
            public int WalkView;
            public FollowerPose Follow;
            public Vector2 SwoonPos;
            public Vector2 Offset;       // ecart entre l'image et la vraie position
        }

        private float _fearScanTimer;

        // Avant les etudiantes, en jeu normal seulement : ailleurs les peurs s'eteignent d'elles-memes
        private void UpdateGirlMoods(float dt)
        {
            GirlArtV3.Tick();
            _fearScanTimer -= dt;
            if (_fearScanTimer > 0f || !CharacterArtV2.Active) return;
            _fearScanTimer = FearScan;

            bool calm = IsMorganaDuelActive() || IsPlayerInTree() || _enemies.Count == 0 && !_bossActive;
            int near = 0, afraid = 0;
            if (!calm)
            {
                ScanFear(_roamingGirls, ref near, ref afraid);
                ScanFear(_followers, ref near, ref afraid);
            }
            if (!calm)
            {
                // Tout un petit groupe reagit ; dans une foule, seulement les plus proches du danger
                int limit = near <= 5 ? 5 : Mathf.Min(6, 3 + near / 10);
                while (afraid < limit)
                {
                    GirlEntity next = NearestToScare(_followers, NearestToScare(_roamingGirls, null));
                    if (next == null) break;
                    StartFear(next);
                    afraid++;
                }
            }
            if (_followers.Count > 0 && (_playerPos - WorldConfig.AltarPos).sqrMagnitude < 64f) WarmLevitation();
        }

        private void ScanFear(System.Collections.Generic.List<GirlEntity> girls, ref int near, ref int afraid)
        {
            Vector2 cam = _cam != null ? (Vector2)_cam.transform.position : _playerPos;
            for (int i = 0; i < girls.Count; i++)
            {
                GirlEntity g = girls[i];
                GirlMood m = g.Mood;
                m.ThreatDist = 99f;
                Vector2 off = g.Pos - cam;
                bool shown = Mathf.Abs(off.x) < 20f && Mathf.Abs(off.y) < 12f;
                if (shown && g.CharmProgress < 0.01f && m.SwoonAt < 0f) FindThreat(g.Pos, m);
                if (m.ThreatDist < FearEnter + 3f) GirlArtV3.Warm(g.Type.Index, g.Variant, GirlArtV3.Clip.Fear, m.ThreatX < g.Pos.x);
                if (m.ThreatDist < FearExit) near++;

                bool feels = m.Afraid && Time.time < m.FearUntil;
                if (feels && (m.ThreatDist < FearExit || Time.time - m.FearFrom < FearMinHold))
                {
                    m.FearUntil = Time.time + 0.5f;
                    afraid++;
                }
                else if (m.Afraid)
                {
                    m.Afraid = false;
                    m.CalmUntil = Time.time + 0.7f;
                }
            }
        }

        private void FindThreat(Vector2 pos, GirlMood m)
        {
            float best = 99f;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || e.Go == null || e.IsRetreating || e.IsVictoryFleeing || e.StunTimer > 0f) continue;
                float d = Vector2.Distance(e.Pos, pos);
                if (d >= best) continue;
                best = d;
                m.ThreatX = e.Pos.x;
            }
            if (_bossActive && _bossSr != null && _bossSr.enabled)
            {
                Vector2 b = _bossSr.transform.position;
                float d = Vector2.Distance(b, pos) - 1.2f;
                if (d < best) { best = d; m.ThreatX = b.x; }
            }
            m.ThreatDist = best;
        }

        private static GirlEntity NearestToScare(System.Collections.Generic.List<GirlEntity> girls, GirlEntity best)
        {
            float dist = best != null ? best.Mood.ThreatDist : FearEnter;
            for (int i = 0; i < girls.Count; i++)
            {
                GirlMood m = girls[i].Mood;
                if (m.Afraid || Time.time < m.CalmUntil || m.ThreatDist >= dist) continue;
                dist = m.ThreatDist;
                best = girls[i];
            }
            return best;
        }

        private static void StartFear(GirlEntity g)
        {
            GirlMood m = g.Mood;
            m.Afraid = true;
            m.FearFrom = Time.time + Mathf.Repeat(g.Seed * 0.37f, 0.22f); // pas toutes a la meme seconde
            m.FearUntil = m.FearFrom + 0.5f;
            m.LookLeft = m.ThreatX < g.Pos.x;
        }

        private void WarmLevitation()
        {
            // Une planche par passage : rien ne se charge d'un coup au moment du sacrifice
            for (int i = 0; i < _followers.Count; i++)
            {
                GirlEntity f = _followers[i];
                if (GirlArtV3.IsLoaded(f.Type.Index, f.Variant, GirlArtV3.Clip.Levitate, f.DesignLeft)) continue;
                GirlArtV3.Warm(f.Type.Index, f.Variant, GirlArtV3.Clip.Levitate, f.DesignLeft);
                return;
            }
        }

        /// <summary>Image du moment, ou null pour garder le dessin des autres cartes. L'image peut suivre la vraie position avec un petit retard.</summary>
        private Sprite GetGirlMoodSprite(GirlEntity g, bool inLove, bool walking, float followDt)
        {
            if (!CharacterArtV2.Active) return null;
            GirlMood m = g.Mood;
            int type = g.Type.Index;
            float dt = followDt >= 0f ? followDt : Time.deltaTime;
            Vector2 drawn = followDt >= 0f ? m.Follow.Position : g.Pos;
            Vector2 motion = m.Seen ? drawn - m.Previous : Vector2.zero;
            m.Previous = drawn;
            float moveX = motion.x;
            if (!m.Seen) { m.Clock = g.Seed * 1.37f; moveX = 0f; }
            m.Clock += dt;

            // Coup de coeur : une fois, quand une etudiante libre se met a suivre
            if (m.Seen && inLove && !m.InLove)
            {
                m.SwoonAt = 0f;
                m.Afraid = false;
                m.LookLeft = _playerPos.x < g.Pos.x;
                m.SwoonPos = drawn + m.Offset;
                GirlArtV3.Warm(type, g.Variant, GirlArtV3.Clip.CharmedIdle, m.LookLeft);
            }
            if (!inLove) m.SwoonAt = -1f;
            m.InLove = inLove;
            m.Seen = true;

            // Sur mobile le sprite de creation sert aussi de repli pendant le premier
            // chargement pour que restaurer une grande meute respecte le budget par image.
            Sprite shown = (m.Drawn || _touchMode) ? g.Sr.sprite : null;
            Sprite sp;
            if (m.SwoonAt >= 0f)
            {
                // Elle reste sur place le temps de tomber amoureuse, puis rejoint sa vraie position
                m.Offset = Vector2.ClampMagnitude(m.SwoonPos - drawn, SwoonMaxLag);
                m.SwoonPos = drawn + m.Offset;
                m.SwoonAt += dt;
                g.DesignLeft = m.LookLeft;
                sp = GirlArtV3.Get(type, g.Variant, GirlArtV3.Clip.Swoon, GirlArtV3.SwoonFrame(m.SwoonAt), g.DesignLeft, shown);
                if (m.SwoonAt >= GirlArtV3.SwoonDuration) m.SwoonAt = -1f;
            }
            else if (m.Afraid && Time.time >= m.FearFrom && Time.time < m.FearUntil)
                sp = FearSprite(g, m, moveX, walking, shown, dt);
            else
            {
                bool catchUp = m.Offset.sqrMagnitude > 0.05f;
                m.Offset = Vector2.MoveTowards(m.Offset * Mathf.Exp(-dt * 5f), Vector2.zero, dt * 0.6f);
                if (catchUp && inLove) g.DesignLeft = m.Offset.x > 0f;
                if (walking || catchUp)
                {
                    Vector2 heading = catchUp ? -m.Offset : motion;
                    if (followDt >= 0f && !catchUp) m.WalkView = m.Follow.View;
                    else if (heading.sqrMagnitude > 9f || !m.Drawn) m.WalkView = g.DesignLeft ? 4 : 0;
                    else m.WalkView = DirectionalArt.Facing(heading, m.WalkView, true);
                    sp = GirlArtV3.Get(type, g.Variant, inLove ? GirlArtV3.Clip.CharmedWalk : GirlArtV3.Clip.Walk,
                        (walking ? g.Walk.Frame : Mathf.FloorToInt(m.Clock * 14f)) + (int)g.Seed, g.DesignLeft, shown, m.WalkView);
                }
                else
                    sp = inLove
                        ? GirlArtV3.Get(type, g.Variant, GirlArtV3.Clip.CharmedIdle, GirlArtV3.CharmedFrame(m.Clock), g.DesignLeft, shown)
                        : GirlArtV3.Get(type, g.Variant, GirlArtV3.Clip.Idle, GirlArtV3.IdleFrame(m.Clock), g.DesignLeft, shown);
            }
            if (g.CharmProgress > 0.05f) GirlArtV3.Warm(type, g.Variant, GirlArtV3.Clip.Swoon, _playerPos.x < g.Pos.x);
            if (m.Offset != Vector2.zero) g.Go.transform.position += (Vector3)m.Offset;
            m.Drawn = sp != null;
            return sp;
        }

        // Elle fait face au danger : recul a petits pas, puis elle tremble ; en marchant, ses pas suivent son deplacement
        private Sprite FearSprite(GirlEntity g, GirlMood m, float moveX, bool walking, Sprite shown, float dt)
        {
            float side = m.ThreatX - g.Pos.x;
            if (Mathf.Abs(side) > 0.5f) m.LookLeft = side < 0f;
            g.DesignLeft = m.LookLeft;
            float facing = m.LookLeft ? -1f : 1f;
            float t = Time.time - m.FearFrom;
            int frame;
            if (walking && !g.Walk.IsStill)
            {
                m.Offset = Vector2.MoveTowards(m.Offset, Vector2.zero, dt * 1.2f);
                frame = moveX * facing > 0f ? 5 - g.Walk.Frame % 6 : g.Walk.Frame % 6; // vers le danger : les pas s'inversent
            }
            else
            {
                m.Offset = Vector2.MoveTowards(m.Offset, new Vector2(-facing * FearRecoil, 0f), dt * (FearRecoil / FearRecoilTime + 0.1f));
                frame = t < FearRecoilTime ? Mathf.FloorToInt(t / 0.09f) : 5 + Mathf.FloorToInt(t * 9f) % 2;
            }
            return GirlArtV3.Get(g.Type.Index, g.Variant, GirlArtV3.Clip.Fear, frame, m.LookLeft, shown);
        }

        /// <summary>Envol du sacrifice : elle s'eleve sur place, flotte, puis l'Autel l'attire et elle se fond dans la lumiere rouge.</summary>
        private void PoseSacrificeGhost(SacrificeGhost g, out Vector2 ground)
        {
            float pull = Mathf.Min(1.05f, g.Duration * 0.72f);
            float pullT = Mathf.Clamp01((g.Elapsed - (g.Duration - pull)) / pull);
            float ease = pullT * pullT * (3f - 2f * pullT);
            float rise = Mathf.Clamp01(g.Elapsed / Mathf.Min(0.55f, g.Duration * 0.6f));
            rise = 1f - (1f - rise) * (1f - rise);

            float radius = Mathf.Lerp(g.StartRadius, 0.12f, ease);
            float angle = g.Angle + ease * Mathf.Min(2.6f, g.SpinTotalRad * 0.5f);
            ground = g.CenterPos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            float wave = Mathf.Sin(g.Elapsed * 3.4f + g.Angle * 2f) * 0.10f * rise * (1f - ease);
            g.Go.transform.position = new Vector3(ground.x, ground.y + rise * 1.15f + wave, 0f);

            float melt = Mathf.Clamp01((pullT - 0.72f) / 0.28f);
            g.Go.transform.localScale = Vector3.one * (GirlScale * Mathf.Lerp(1f, 0.62f, melt));
            Color tint = Color.Lerp(Color.white, GhostCrimson, melt * 0.85f);
            tint.a = 1f - melt * melt;
            g.Sr.color = tint;
            // Celle de devant passe devant, sans jamais couvrir les ondes de l'Autel
            g.Sr.sortingOrder = 5050 + Mathf.Clamp(Mathf.RoundToInt((g.CenterPos.y - ground.y) * 5f), -40, 40);

            GirlEntity girl = g.Girl;
            if (girl == null) return;
            float riseTime = Mathf.Min(0.30f, g.Duration * 0.35f);
            int frame = g.Elapsed < riseTime
                ? Mathf.FloorToInt(g.Elapsed / riseTime * 3f)
                : 3 + (Mathf.FloorToInt((g.Elapsed - riseTime) / GhostFrameTime) + (int)girl.Seed) % 5;
            Sprite sp = GirlArtV3.Get(girl.Type.Index, girl.Variant, GirlArtV3.Clip.Levitate, frame, girl.DesignLeft, g.Sr.sprite);
            if (sp == null) return;
            g.Sr.sprite = sp;
            ApplyContour(g.Sr);
        }

        // Duel de Morgana : la spirale d'origine, inchangee, sauf le jaune de l'offrande devenu cramoisi
        private static void PoseDuelGhost(SacrificeGhost g, float t, bool calm, out Vector2 pos)
        {
            float start = Mathf.Lerp(0.05f, 0.25f, Mathf.Clamp01((g.Duration - 0.18f) / 0.55f));
            float spiral = Mathf.Clamp01((t - start) / Mathf.Max(0.15f, 1f - start));
            float radius = Mathf.Lerp(g.StartRadius, 0.08f, spiral * spiral);
            float angle = g.Angle + spiral * (g.SpinTotalRad > 0.1f ? g.SpinTotalRad : 5.2f);
            float lift = Mathf.Sin(t * Mathf.PI) * Mathf.Lerp(1.35f, 2.25f, Mathf.Clamp01(g.Duration / 0.85f));

            pos = g.CenterPos + new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
            g.Go.transform.position = new Vector3(pos.x, pos.y + lift, 0f);
            g.Go.transform.localScale = Vector3.one * (GirlScale * Mathf.Lerp(1f, 0.25f, spiral * spiral));
            g.Sr.color = Color.Lerp(calm ? GameCatalog.Hex("#b91c3a") : GameCatalog.Hex("#fb7185"), GameCatalog.Hex("#e11d48"), t);
            g.Sr.sortingOrder = 5050;
        }

        private static readonly Color GhostCrimson = new Color(0.80f, 0.06f, 0.20f, 1f);
    }
}

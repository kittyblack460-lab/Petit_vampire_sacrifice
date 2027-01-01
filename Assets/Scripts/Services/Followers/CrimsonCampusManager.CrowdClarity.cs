using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Lisibilite de la foule : etudiantes plus petites, espace libre autour du vampire,
    /// vampire et ennemis toujours dessines devant les etudiantes qui les recouvrent.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private const float GirlScale = 0.74f;
        private const int MaxVisibleFollowers = 40;    // les autres comptent toujours, sans etre dessinees
        private const int MaxPanicFollowers = 65;      // etudiantes qui fuient au plus quand toute la meute se disperse
        private const float PackClearRadius = 2.1f;    // aucune suiveuse plus pres du vampire
        private const float PackFirstRowRadius = 2.7f;
        private const float PackRowSpacing = 0.85f;
        private const float PackSlotSpacing = 0.92f;
        private const float PackArcSpan = Mathf.PI * 0.82f;
        private const float PackSeparation = 0.80f;
        private const float CoveringGirlAlpha = 0.38f;

        private float _packRefillTimer;

        private static Vector3 GirlSquash(float x, float y) => new Vector3(x * GirlScale, y * GirlScale, 1f);

        /// <summary>Contourne le vampire au lieu de le traverser, et s'ecarte quand il fonce dans la meute.</summary>
        private Vector2 KeepClearOfPlayer(Vector2 pos, Vector2 target)
        {
            Vector2 rel = pos - _playerPos;
            float d = rel.magnitude;
            Vector2 goal = target - _playerPos;
            float goalDist = goal.magnitude;
            if (goalDist < PackClearRadius)
            {
                goal = goalDist > 0.05f ? goal / goalDist : -new Vector2(Mathf.Cos(_facingAngle), Mathf.Sin(_facingAngle));
                goal *= PackClearRadius + 0.2f;
                target = _playerPos + goal;
            }

            float ang = d > 0.05f ? Mathf.Atan2(rel.y, rel.x) : _facingAngle + Mathf.PI;
            float turn = Mathf.DeltaAngle(ang * Mathf.Rad2Deg, Mathf.Atan2(goal.y, goal.x) * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            if (d < PackClearRadius)
            {
                ang += Mathf.Clamp(turn, -0.45f, 0.45f);
                return _playerPos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (PackClearRadius + 0.5f);
            }

            // Le trajet direct passe-t-il trop pres du vampire ?
            Vector2 path = target - pos;
            float lenSq = path.sqrMagnitude;
            if (lenSq < 0.01f) return target;
            float along = Mathf.Clamp01(Vector2.Dot(-rel, path) / lenSq);
            if ((rel + path * along).sqrMagnitude >= PackClearRadius * PackClearRadius * 0.92f) return target;
            ang += Mathf.Clamp(turn, -0.8f, 0.8f);
            return _playerPos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Mathf.Max(d, PackClearRadius + 0.5f);
        }

        /// <summary>
        /// Une etudiante qui recouvre le vampire ou un ennemi passe derriere lui et devient translucide.
        /// Retourne l'ordre d'affichage ; tint.a porte la transparence.
        /// </summary>
        private int ApplyCrowdClarity(GirlEntity g, int order, float dt, ref Color tint)
        {
            float targetAlpha = 1f;
            if (_playerSr != null && !_isDead && !IsPlayerInTree() && Covers(g.Pos, _playerPos))
            {
                order = Mathf.Min(order, _playerSr.sortingOrder - 6); // sous la cape et le voile du Dash
                targetAlpha = CoveringGirlAlpha;
            }
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || !Covers(g.Pos, e.Pos) || e.Sr == null || !e.Sr.enabled) continue;
                order = Mathf.Min(order, e.Sr.sortingOrder - 4); // sous l'aura et le lisere de l'ennemi
                targetAlpha = CoveringGirlAlpha;
            }
            g.FadeAlpha = Mathf.MoveTowards(g.FadeAlpha, targetAlpha, dt * 5f);
            tint.a *= g.FadeAlpha;
            return order;
        }

        private static bool Covers(Vector2 girl, Vector2 other)
        {
            return Mathf.Abs(girl.x - other.x) < 0.95f && Mathf.Abs(girl.y - other.y) < 1.35f;
        }

        /// <summary>Une place libre dans la meute visible est reprise par une etudiante deja charmee mais non dessinee.</summary>
        private void RefillVisiblePack(float dt)
        {
            _packRefillTimer -= dt;
            if (_packRefillTimer > 0f) return;
            _packRefillTimer = 0.35f;
            if (_followers.Count >= MaxVisibleFollowers || _isDead || IsPlayerInTree() || IsMorganaDuelActive() || IsVictorySequenceActive()) return;
            RevealHiddenFollower();
        }

        /// <summary>Quand toute la meute se disperse, les etudiantes non dessinees apparaissent et fuient avec les autres.</summary>
        private void RevealHiddenPack()
        {
            while (_followers.Count < MaxPanicFollowers && RevealHiddenFollower()) { }
        }

        private bool RevealHiddenFollower()
        {
            if (_state == null || _followers.Count >= GetTotalGirls()) return false;
            for (int t = GameCatalog.GirlTypes.Length - 1; t >= 0; t--)
            {
                GirlArchetype type = GameCatalog.GirlTypes[t];
                if (type.Index < 0 || type.Index >= _state.girlCounts.Length) continue;
                int visible = 0;
                for (int i = 0; i < _followers.Count; i++)
                    if (_followers[i].Type == type) visible++;
                if (visible >= _state.girlCounts[type.Index]) continue;

                Vector2 slot = FindSafeWalkablePos(GetBlockSlotTarget(_followers.Count, _followers.Count + 1), FollowerNavPad);
                GirlEntity g = CreateGirlEntity(type, slot, true);
                g.FadeAlpha = 0f;
                g.Sr.color = new Color(1f, 1f, 1f, 0f);
                _followers.Add(g);
                return true;
            }
            return false;
        }
    }
}

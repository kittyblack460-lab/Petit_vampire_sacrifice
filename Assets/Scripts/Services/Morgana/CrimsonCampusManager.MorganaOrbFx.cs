using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // ORBES DE MORGANA : visee -> verrouillage -> tir
        // 1) VISEE      : couloirs pales qui suivent le joueur, les orbes se forment devant Morgana
        // 2) VERROUILLE : eclat blanc + son, les couloirs ne bougent plus et se remplissent
        // 3) TIR        : depart ralenti, puis chaque orbe suit exactement son couloir
        // Un couloir par orbe : le passage sur se voit entre deux couloirs.
        // =====================================================================
        private const float MorganaOrbLockProg = 0.36f;
        private const float MorganaOrbHitRadius = 0.55f;
        private const float MorganaOrbMuzzleDist = 1.5f;
        private const float MorganaOrbLaunchEaseSec = 0.35f;
        private const float MorganaOrbChargeScale = 0.46f; // petites tant qu'elles sont serrees devant Morgana
        private const float MorganaOrbImpactSec = 0.34f;

        private struct MorganaOrbImpact
        {
            public Vector2 Pos;
            public float Age;
            public float Size;
        }

        private readonly List<MorganaOrbImpact> _morganaOrbImpacts = new List<MorganaOrbImpact>(16);
        private readonly List<SpriteRenderer> _morganaChargeOrbs = new List<SpriteRenderer>(9);
        private bool _morganaOrbLocked;
        private bool _morganaOrbRadial;

        private float GetMorganaOrbWarnSec()
        {
            float sec = _morganaDuelPhase >= 3 ? 1.30f : (_morganaDuelPhase == 2 ? 1.38f : 1.48f);
            return _morganaIsNgPlusDuel ? sec - 0.08f : sec;
        }

        private int GetMorganaOrbCount()
        {
            int count = _morganaDuelPhase >= 3 ? 7 : (_morganaDuelPhase == 2 ? 5 : 3);
            return _morganaIsNgPlusDuel ? count + 2 : count;
        }

        private float GetMorganaOrbAngle(int k, int count)
        {
            // Joueur invisible : Morgana ne vise plus, elle tire tout autour d'elle
            if (_morganaOrbRadial) return _morganaPreShootAimAngle + k * (Mathf.PI * 2f / count);
            float step = _morganaDuelPhase >= 3 ? 20f : (_morganaDuelPhase == 2 ? 22f : 24f);
            return _morganaPreShootAimAngle + (k - (count - 1) * 0.5f) * step * Mathf.Deg2Rad;
        }

        private Vector2 GetMorganaOrbOrigin()
        {
            return _morganaPos + Vector2.up * 0.68f;
        }

        private void BeginMorganaOrbAim()
        {
            _morganaOrbLocked = false;
            _morganaOrbRadial = IsPlayerInvisible();
        }

        private void UpdateMorganaOrbAim(float bossDt, float prog)
        {
            if (_morganaOrbLocked) return;
            _morganaOrbRadial = IsPlayerInvisible();
            if (prog >= MorganaOrbLockProg)
            {
                _morganaOrbLocked = true;
                _audio?.PlayAt("inquisitor_aim", _morganaPos);
                return;
            }
            if (_morganaOrbRadial) return;
            Vector2 toPlayer = _morganaLastKnownPlayerPos + Vector2.up * 0.35f - GetMorganaOrbOrigin();
            if (toPlayer.sqrMagnitude < 0.04f) return;
            float target = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;
            _morganaPreShootAimAngle = Mathf.LerpAngle(_morganaPreShootAimAngle * Mathf.Rad2Deg, target, Mathf.Min(1f, bossDt * 9f)) * Mathf.Deg2Rad;
        }

        private void FireMorganaOrbFan()
        {
            _morganaCastPoseTimer = 0.42f;
            Vector2 origin = GetMorganaOrbOrigin();
            int count = GetMorganaOrbCount();
            float speed = _morganaDuelPhase >= 3 ? 8.0f : (_morganaDuelPhase == 2 ? 7.4f : 6.8f);
            if (_morganaIsNgPlusDuel) speed += 0.5f;

            for (int k = 0; k < count; k++)
            {
                float a = GetMorganaOrbAngle(k, count);
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Vector2 muzzle = origin + dir * MorganaOrbMuzzleDist;
                SpawnMorganaOrb(muzzle, dir, speed, false);
                AddMorganaOrbImpact(muzzle, 0.45f);
            }
            _audio?.PlayAt("morgana_orb_cast", _morganaPos);
        }

        // Une seule salve d'orbes a lire a la fois : Morgana et ses mirages tirent chacun leur tour
        private bool IsMorganaOrbVolleyBusy()
        {
            for (int i = 0; i < _morganaMirages.Count; i++)
                if (_morganaMirages[i] != null && _morganaMirages[i].Aimed) return true;
            for (int i = 0; i < _morganaOrbs.Count; i++)
                if (!_morganaOrbs[i].IsLance && _morganaOrbs[i].Age < 0.9f) return true;
            return false;
        }

        private void AddMorganaOrbImpact(Vector2 pos, float size)
        {
            if (CrimsonVfxSettings.DecorativeFxEnabled)
                _morganaOrbImpacts.Add(new MorganaOrbImpact { Pos = pos, Size = size });
        }

        private void UpdateMorganaOrbImpacts(float dt)
        {
            for (int i = _morganaOrbImpacts.Count - 1; i >= 0; i--)
            {
                MorganaOrbImpact fx = _morganaOrbImpacts[i];
                fx.Age += dt;
                if (fx.Age >= MorganaOrbImpactSec) _morganaOrbImpacts.RemoveAt(i);
                else _morganaOrbImpacts[i] = fx;
            }
        }

        // Orbes en formation devant Morgana, chacune a l'entree de son couloir
        private void UpdateMorganaChargeOrbs(float prog)
        {
            int count = _morganaPreShootKind == MorganaPreShootKind.OrbFan ? GetMorganaOrbCount() : 0;
            while (_morganaChargeOrbs.Count < count)
            {
                GameObject go = new GameObject("MorganaChargeOrb");
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 5435;
                _morganaChargeOrbs.Add(sr);
            }

            float grow = EaseOutCubic(Mathf.Clamp01(prog / 0.75f));
            float shake = prog > 0.80f ? 0.05f : 0f;
            for (int k = 0; k < _morganaChargeOrbs.Count; k++)
            {
                SpriteRenderer sr = _morganaChargeOrbs[k];
                if (sr == null) continue;
                sr.enabled = k < count;
                if (k >= count) continue;
                float a = GetMorganaOrbAngle(k, count);
                Vector2 pos = GetMorganaOrbOrigin() + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * MorganaOrbMuzzleDist;
                pos += new Vector2(Mathf.Sin(_morganaAnimT * 71f + k), Mathf.Cos(_morganaAnimT * 63f + k)) * shake;
                sr.transform.position = new Vector3(pos.x, pos.y, 0f);
                sr.sprite = MorganaFxArt.Loop("orbe", _morganaAnimT + k * 0.05f, Mathf.Lerp(8f, 20f, prog));
                sr.transform.localScale = Vector3.one * Mathf.Lerp(0.12f, MorganaOrbChargeScale, grow);
                sr.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.55f, 1f, prog));
            }
        }

        private void HideMorganaChargeOrbs()
        {
            for (int k = 0; k < _morganaChargeOrbs.Count; k++)
                if (_morganaChargeOrbs[k] != null) _morganaChargeOrbs[k].enabled = false;
        }

        private void DestroyMorganaChargeOrbs()
        {
            for (int k = 0; k < _morganaChargeOrbs.Count; k++)
                if (_morganaChargeOrbs[k] != null) Destroy(_morganaChargeOrbs[k].gameObject);
            _morganaChargeOrbs.Clear();
        }

        // --------------------------------------------------------------- DESSIN

        private void DrawMorganaOrbWindup(float prog)
        {
            Vector2 o = GetMorganaOrbOrigin() + MorganaFeetOffset;
            int count = GetMorganaOrbCount();
            const float start = MorganaOrbMuzzleDist - MorganaOrbHitRadius;
            const float width = MorganaOrbHitRadius * 2f;
            float locked = Mathf.InverseLerp(MorganaOrbLockProg, 1f, prog);
            float flash = _morganaOrbLocked ? 1f - Mathf.Clamp01(locked / 0.22f) : 0f;

            for (int k = 0; k < count; k++)
            {
                float a = GetMorganaOrbAngle(k, count);
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float len = GetMorganaLaneLength(o, dir);
                if (!_morganaOrbLocked)
                {
                    // Visee : couloir pale, un simple trait clair au milieu
                    Color pale = WithAlpha(MorganaDangerRed, 0.16f);
                    Color line = WithAlpha(MorganaDangerEdge, 0.42f);
                    _morganaDangerGround.Lane(o, dir, start, len, width, pale, WithAlpha(MorganaDangerRed, 0.08f));
                    _morganaDangerGround.Lane(o, dir, start, len, 0.06f, line, WithAlpha(MorganaDangerEdge, 0.12f));
                    continue;
                }

                DrawMorganaLane(o, dir, len, width, locked, 1f, start);
                DrawMorganaLaneChevrons(o, dir, start, len, WithAlpha(MorganaDangerEdge, 0.50f));
                if (flash > 0f)
                {
                    Color white = WithAlpha(MorganaDangerEdge, 0.75f * flash);
                    _morganaDangerGround.Lane(o, dir, start, len, width, white, WithAlpha(MorganaDangerEdge, 0.35f * flash));
                }
            }
        }

        // Pointes qui filent dans le sens du tir
        private void DrawMorganaLaneChevrons(Vector2 o, Vector2 dir, float start, float len, Color c)
        {
            const float gap = 2.6f;
            Sprite tip = MorganaFxArt.Get("couloir_pointe");
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            for (float d = start + Mathf.Repeat(_morganaAnimT * 5.5f, gap); d < len - 0.5f; d += gap)
                _morganaDangerFx.Draw(tip, o + dir * d, angle, 0.72f, c, -9929);
        }

        // Compte a rebours commun a toutes les attaques : l'anneau se referme sur Morgana, elle tire quand il la touche
        private void DrawMorganaCountdownRing(float prog)
        {
            const float target = 1.25f;
            float radius = Mathf.Lerp(3.6f, target, prog);
            float last = Mathf.InverseLerp(0.80f, 1f, prog);
            _morganaDangerGround.Ring(_morganaPos, target, 0.08f, WithAlpha(MorganaDangerEdge, 0.45f));
            _morganaDangerGround.Ring(_morganaPos, radius, Mathf.Lerp(0.14f, 0.26f, prog),
                WithAlpha(Color.Lerp(MorganaDangerRed, MorganaDangerEdge, last), Mathf.Lerp(0.45f, 1f, prog)));
        }

        private void DrawMorganaOrbsInFlight()
        {
            bool frozen = IsFreezeSuperActive();
            for (int i = 0; i < _morganaOrbs.Count; i++)
            {
                MorganaOrb orb = _morganaOrbs[i];
                if (orb == null || orb.IsLance) continue;
                Vector2 dir = orb.Vel.normalized;
                Vector2 ground = orb.Pos + MorganaFeetOffset;

                // Au sol : la taille exacte qui touche, et le bout de couloir que l'orbe va parcourir
                _morganaDangerGround.Disc(ground, orb.HitRadius, WithAlpha(MorganaDangerRed, 0.55f), WithAlpha(MorganaDangerRed, 0.40f));
                _morganaDangerGround.Ring(ground, orb.HitRadius, 0.07f, WithAlpha(MorganaDangerEdge, 0.80f));
                if (frozen) continue;
                // Le couloir reste visible devant l'orbe jusqu'au bout : on ne traverse pas a l'aveugle
                float ahead = GetMorganaLaneLength(ground, dir);
                float soft = Mathf.Min(3.4f, ahead);
                _morganaDangerGround.Lane(ground, dir, 0f, ahead, orb.HitRadius * 2f, WithAlpha(MorganaDangerRed, 0.22f), WithAlpha(MorganaDangerRed, 0.12f));
                _morganaDangerGround.Lane(ground, dir, 0f, soft, orb.HitRadius * 2f, WithAlpha(MorganaDangerRed, 0.30f), WithAlpha(MorganaDangerRed, 0f));
                float side = orb.HitRadius - MorganaEdgeWidth * 0.5f;
                _morganaDangerGround.Lane(ground, dir, 0f, ahead, 0.06f, WithAlpha(MorganaDangerEdge, 0.45f), WithAlpha(MorganaDangerEdge, 0.16f), side);
                _morganaDangerGround.Lane(ground, dir, 0f, ahead, 0.06f, WithAlpha(MorganaDangerEdge, 0.45f), WithAlpha(MorganaDangerEdge, 0.16f), -side);

                // En l'air : halo et trainee effilee qui s'allonge avec la vitesse
                _morganaDangerAir.Disc(orb.Pos, 1.05f, WithAlpha(MorganaDangerRed, 0.42f), WithAlpha(MorganaDangerRed, 0f));
                if (!CrimsonVfxSettings.DecorativeFxEnabled) continue;
                float tail = Mathf.Min(2.6f, orb.Age * 5f);
                float wave = 1f + 0.12f * Mathf.Sin(_morganaAnimT * 26f + i * 1.7f);
                _morganaDangerAir.Taper(orb.Pos, orb.Pos - dir * tail, 0.92f * wave, WithAlpha(MorganaDangerRed, 0.85f), WithAlpha(MorganaDangerRed, 0f));
                _morganaDangerAir.Taper(orb.Pos, orb.Pos - dir * (tail * 0.55f), 0.42f * wave, WithAlpha(MorganaDangerEdge, 0.90f), WithAlpha(MorganaDangerEdge, 0f));
            }

            for (int i = 0; i < _morganaOrbImpacts.Count; i++)
            {
                MorganaOrbImpact fx = _morganaOrbImpacts[i];
                float t = fx.Age / MorganaOrbImpactSec;
                _morganaDangerFx.Draw(MorganaFxArt.Once("orbe_impact", t), fx.Pos, i * 47f, fx.Size, Color.white, 5437);
            }
        }
    }
}

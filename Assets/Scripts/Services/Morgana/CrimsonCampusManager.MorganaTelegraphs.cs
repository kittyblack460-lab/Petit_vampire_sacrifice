using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // ANNONCES D'ATTAQUE DE MORGANA
        // Code couleur fixe, identique sur toutes les cartes :
        //   rouge a bord blanc = danger   or = but   rose = charme   violet = Morgana
        // Chaque zone se remplit jusqu'a l'impact. Zone dessinee = zone qui touche.
        // =====================================================================
        private static readonly Color MorganaDangerRed = GameCatalog.Hex("#ff1f3a");
        private static readonly Color MorganaDangerEdge = GameCatalog.Hex("#fff1f2");
        private static readonly Color MorganaGoalGold = GameCatalog.Hex("#fde047");
        private static readonly Color MorganaCharmPink = GameCatalog.Hex("#f472b6");
        private static readonly Color MorganaSignatureViolet = GameCatalog.Hex("#a855f7");

        // Le centre touche du joueur est a 0.35u au-dessus de ses pieds : on dessine la trajectoire au niveau des pieds
        private static readonly Vector2 MorganaFeetOffset = new Vector2(0f, -0.35f);
        private const float MorganaEdgeWidth = 0.10f;

        private readonly MorganaGroundCanvas _morganaVeilCanvas = new MorganaGroundCanvas("MorganaArenaVeil", -9979);
        private readonly MorganaGroundCanvas _morganaDangerGround = new MorganaGroundCanvas("MorganaDangerGround", -9930);
        private readonly MorganaGroundCanvas _morganaDangerAir = new MorganaGroundCanvas("MorganaDangerAir", 5428);

        private static Color WithAlpha(Color c, float a)
        {
            return new Color(c.r, c.g, c.b, a);
        }

        private void ClearMorganaTelegraphs()
        {
            _morganaOrbImpacts.Clear();
            _morganaDangerGround.Clear();
            _morganaDangerAir.Clear();
            _morganaDangerFx.Clear();
        }

        private void DestroyMorganaTelegraphs()
        {
            _morganaVeilCanvas.Destroy();
            _morganaDangerGround.Destroy();
            _morganaDangerAir.Destroy();
            _morganaDangerFx.Destroy();
        }

        private void UpdateMorganaTelegraphs()
        {
            Material mat = _morganaAntagSr != null ? _morganaAntagSr.sharedMaterial : null;

            // Voile sombre sur le sol de l'arene, sous les personnages : les dangers et les buts ressortent
            _morganaVeilCanvas.Begin();
            float veil = Mathf.Lerp(0.34f, 0.54f, Mathf.InverseLerp(0.45f, 1f, _morganaEclipseBlend)) * Mathf.Clamp01(_morganaEclipseBlend / 0.30f);
            Color night = new Color(0.030f, 0.012f, 0.055f, veil);
            _morganaVeilCanvas.Disc(WorldConfig.AltarPos, MorganaArenaRadius, night, night);
            _morganaVeilCanvas.Arc(WorldConfig.AltarPos, MorganaArenaRadius, MorganaArenaRadius + 9f, 0f, Mathf.PI * 2f, night, WithAlpha(night, veil * 0.55f));
            _morganaVeilCanvas.End(mat);

            _morganaDangerFx.Begin();
            _morganaDangerGround.Begin();
            _morganaDangerAir.Begin();
            if (_morganaMode == MorganaMode.DuelActive || _morganaMode == MorganaMode.PhaseTransition)
            {
                DrawMorganaPreShootZones();
                DrawMorganaSecondLanceWave();
                DrawMorganaCircles();
                DrawMorganaBeams();
                DrawMorganaMirageAim();
                DrawMorganaWaves();
                DrawMorganaOrbsInFlight();
            }
            _morganaDangerGround.End(mat);
            _morganaDangerAir.End(mat);
            _morganaDangerFx.End();
        }

        // Intensite commune : fond leger, partie remplie plus forte, eclat dans les derniers instants
        private static void GetMorganaZoneAlphas(float prog, out float fill, out float edge)
        {
            float last = Mathf.InverseLerp(0.80f, 1f, prog);
            fill = Mathf.Lerp(0.36f, 0.62f, last);
            edge = Mathf.Lerp(0.70f, 1f, prog);
        }

        private void DrawMorganaPreShootZones()
        {
            if (_morganaPreShootKind == MorganaPreShootKind.None) return;
            float p = GetMorganaPreShootProgress01();
            GetMorganaZoneAlphas(p, out float fill, out float edge);
            DrawMorganaCountdownRing(p);

            if (_morganaPreShootKind == MorganaPreShootKind.OrbFan)
            {
                DrawMorganaOrbWindup(p);
                return;
            }

            if (_morganaPreShootKind == MorganaPreShootKind.LanceStorm)
            {
                DrawMorganaLanceLanes(_morganaLanceWaveAngleOffset, p, 1f);
                DrawMorganaLanceLanes(_morganaLanceWaveAngleOffset + 15f * Mathf.Deg2Rad, 0f, 0.45f);
                return;
            }

            if (_morganaPreShootKind == MorganaPreShootKind.Shockwave)
            {
                // Les deux passages restent vides : c'est la qu'il faut aller
                const float reach = 13f;
                float gap = MorganaShockwaveGapHalfDeg * Mathf.Deg2Rad;
                for (int side = 0; side < 2; side++)
                {
                    float a0 = _morganaPreShootAimAngle + side * Mathf.PI + gap;
                    float a1 = _morganaPreShootAimAngle + (side + 1) * Mathf.PI - gap;
                    _morganaDangerGround.Arc(_morganaPos, 0.8f, reach, a0, a1, WithAlpha(MorganaDangerRed, 0.26f), WithAlpha(MorganaDangerRed, 0.10f));
                    _morganaDangerGround.Arc(_morganaPos, 0.8f, 0.8f + (reach - 0.8f) * p, a0, a1, WithAlpha(MorganaDangerRed, fill * 0.45f), WithAlpha(MorganaDangerRed, fill));
                    DrawMorganaRay(_morganaPos, a0, 0.8f, reach, edge);
                    DrawMorganaRay(_morganaPos, a1, 0.8f, reach, edge);
                }
            }
        }

        private void DrawMorganaRay(Vector2 origin, float angle, float start, float end, float alpha)
        {
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            _morganaDangerGround.Lane(origin, dir, start, end, MorganaEdgeWidth, WithAlpha(MorganaDangerEdge, alpha), WithAlpha(MorganaDangerEdge, alpha * 0.25f));
        }

        // Un couloir complet : fond, remplissage, deux bords blancs
        private void DrawMorganaLane(Vector2 o, Vector2 dir, float len, float width, float prog, float strength, float start = 0.5f)
        {
            GetMorganaZoneAlphas(prog, out float fill, out float edge);
            Color bg = WithAlpha(MorganaDangerRed, 0.24f * strength);
            _morganaDangerGround.Lane(o, dir, start, len, width, bg, bg);
            if (prog > 0f)
            {
                Color fc = WithAlpha(MorganaDangerRed, fill * strength);
                _morganaDangerGround.Lane(o, dir, start, start + (len - start) * prog, width, fc, fc);
            }
            Color ec = WithAlpha(MorganaDangerEdge, edge * strength * 0.85f);
            float off = (width - MorganaEdgeWidth) * 0.5f;
            _morganaDangerGround.Lane(o, dir, start, len, MorganaEdgeWidth, ec, ec, off);
            _morganaDangerGround.Lane(o, dir, start, len, MorganaEdgeWidth, ec, ec, -off);
        }

        private float GetMorganaLaneLength(Vector2 origin, Vector2 dir)
        {
            Vector2 rel = origin - WorldConfig.AltarPos;
            float b = Vector2.Dot(rel, dir);
            float c = rel.sqrMagnitude - MorganaArenaRadius * MorganaArenaRadius;
            float disc = b * b - c;
            return disc > 0f ? Mathf.Max(2f, -b + Mathf.Sqrt(disc)) : MorganaArenaRadius;
        }

        private int GetMorganaLanceCount()
        {
            return _morganaIsNgPlusDuel ? 12 : 8;
        }

        private void DrawMorganaLanceLanes(float angleOffset, float prog, float strength)
        {
            Vector2 o = _morganaPos + Vector2.up * 0.72f + MorganaFeetOffset;
            int count = GetMorganaLanceCount();
            for (int i = 0; i < count; i++)
            {
                float a = angleOffset + i * (Mathf.PI * 2f / count);
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                DrawMorganaLane(o, dir, GetMorganaLaneLength(o, dir), 1.0f, prog, strength);
            }
        }

        private void DrawMorganaSecondLanceWave()
        {
            if (_morganaLanceSecondWaveLeft <= 0f) return;
            float p = 1f - Mathf.Clamp01(_morganaLanceSecondWaveLeft / MorganaLanceSecondWaveSec);
            DrawMorganaLanceLanes(_morganaLanceWaveAngleOffset + 15f * Mathf.Deg2Rad, p, 1f);
        }

        private void DrawMorganaCircles()
        {
            for (int i = 0; i < _morganaCurseCircles.Count; i++)
            {
                MorganaCurseCircle c = _morganaCurseCircles[i];
                if (c.Elapsed < c.WarningDuration)
                {
                    float p = Mathf.Clamp01(c.Elapsed / c.WarningDuration);
                    GetMorganaZoneAlphas(p, out float fill, out float edge);
                    _morganaDangerGround.Disc(c.Pos, c.Radius, WithAlpha(MorganaDangerRed, 0.26f), WithAlpha(MorganaDangerRed, 0.26f));
                    _morganaDangerGround.Disc(c.Pos, c.Radius * p, WithAlpha(MorganaDangerRed, fill * 0.7f), WithAlpha(MorganaDangerRed, fill));
                    _morganaDangerGround.Ring(c.Pos, c.Radius - MorganaEdgeWidth * 0.5f, MorganaEdgeWidth, WithAlpha(MorganaDangerEdge, edge * 0.8f));
                    DrawMorganaCircleWarnArt(c, p, edge);
                    if (c.IsComet && p > 0.45f)
                    {
                        // La comete tombe du ciel dans son cercle
                        float q = (p - 0.45f) / 0.55f;
                        Vector2 fall = new Vector2(0.34f, 0.94f);
                        Vector2 head = c.Pos + fall * (12f * (1f - q));
                        DrawMorganaComet(head, fall);
                    }
                }
                else
                {
                    float at = Mathf.Clamp01((c.Elapsed - c.WarningDuration) / Mathf.Max(0.05f, c.ActiveDuration));
                    Color blast = Color.Lerp(MorganaDangerEdge, MorganaDangerRed, Mathf.Clamp01(at * 2.5f));
                    _morganaDangerGround.Disc(c.Pos, c.Radius, WithAlpha(blast, 0.55f * (1f - at * 0.6f)), WithAlpha(MorganaDangerRed, 0.55f * (1f - at * 0.6f)));
                    _morganaDangerGround.Ring(c.Pos, c.Radius, MorganaEdgeWidth * 2f, WithAlpha(MorganaDangerEdge, 1f - at));
                    DrawMorganaExplosion(c, at);
                }
            }
        }

        private void DrawMorganaBeams()
        {
            Vector2 o = _morganaPos + Vector2.up * 0.55f + MorganaFeetOffset;
            for (int i = 0; i < _morganaEclipseBeams.Count; i++)
            {
                MorganaEclipseBeam b = _morganaEclipseBeams[i];
                Vector2 dir = new Vector2(Mathf.Cos(b.BaseAngle), Mathf.Sin(b.BaseAngle));
                float width = b.Width * 0.56f * 2f;
                float len = Mathf.Min(b.Length, GetMorganaLaneLength(o, dir) + 2f);

                // Cote vers lequel le rayon va tourner
                float sweep = 0.30f;
                float a0 = b.AngularSpeed >= 0f ? b.BaseAngle : b.BaseAngle - sweep;
                Color sweepIn = WithAlpha(MorganaDangerRed, 0.16f);
                _morganaDangerGround.Arc(o, 1.0f, len, a0, a0 + sweep, sweepIn, WithAlpha(MorganaDangerRed, 0.10f));

                if (b.Elapsed < b.WarnDuration)
                {
                    DrawMorganaLane(o, dir, len, width, Mathf.Clamp01(b.Elapsed / b.WarnDuration), 1f);
                    continue;
                }

                float at = Mathf.Clamp01((b.Elapsed - b.WarnDuration) / Mathf.Max(0.05f, b.ActiveDuration));
                float vis = at > 0.90f ? 1f - (at - 0.90f) / 0.10f : 1f;
                _morganaDangerAir.Lane(o, dir, 0.5f, len, width * 1.9f, WithAlpha(MorganaDangerRed, 0.22f * vis), WithAlpha(MorganaDangerRed, 0.16f * vis));
                DrawMorganaBeamArt(o, dir, len, i, vis);
            }
        }

        private void DrawMorganaMirageAim()
        {
            for (int i = 0; i < _morganaMirages.Count; i++)
            {
                MorganaMirage m = _morganaMirages[i];
                if (!m.Aimed) continue;
                float p = Mathf.Clamp01(1f - m.FireCooldown / MorganaMinWarnSec);
                GetMorganaMirageShots(out int shots, out float spread);
                Vector2 o = m.Pos + Vector2.up * 0.6f + MorganaFeetOffset;
                for (int k = 0; k < shots; k++)
                {
                    float a = GetMorganaMirageShotAngle(m, k, shots, spread);
                    DrawMorganaLane(o, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), 14f, 1.1f, p, 1f);
                }
            }
        }

        private void DrawMorganaWaves()
        {
            for (int i = 0; i < _morganaShockwaves.Count; i++)
            {
                MorganaShockwave w = _morganaShockwaves[i];
                float fade = Mathf.Clamp01((w.MaxRadius - w.CurrentRadius) / 2.5f);
                if (w.Harmless)
                {
                    _morganaDangerAir.Ring(w.Center, w.CurrentRadius, 1.1f, WithAlpha(MorganaSignatureViolet, 0.35f * fade));
                    continue;
                }
                const float band = 0.68f;
                float r0 = Mathf.Max(0f, w.CurrentRadius - band), r1 = w.CurrentRadius + band;
                float gap = MorganaShockwaveGapHalfDeg * Mathf.Deg2Rad;
                for (int side = 0; side < 2; side++)
                {
                    float a0 = w.GapAngle + side * Mathf.PI + gap;
                    float a1 = w.GapAngle + (side + 1) * Mathf.PI - gap;
                    _morganaDangerGround.Arc(w.Center, r0, r1, a0, a1, WithAlpha(MorganaDangerRed, 0.45f), WithAlpha(MorganaDangerRed, 0.55f));
                    DrawMorganaWaveCrest(w.Center, w.CurrentRadius, a0, a1);
                    // Trajet a venir, tres leger : on voit ou s'ouvrent les passages
                    _morganaDangerGround.Arc(w.Center, r1, r1 + 6f, a0, a1, WithAlpha(MorganaDangerRed, 0.20f), WithAlpha(MorganaDangerRed, 0f));
                }
            }
        }
    }
}

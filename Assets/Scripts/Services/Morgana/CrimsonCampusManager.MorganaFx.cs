using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // IMAGES DU COMBAT : relie les planches de MorganaFxArt aux zones de MorganaTelegraphs.
        // Les formes au sol gardent la taille exacte qui touche ; les images leur donnent la matiere.
        // =====================================================================
        private const float MorganaPortalK = 0.326f;    // portail de 230 px ramene a l'ancienne largeur de 2 unites
        private const float MorganaZoneArtRadius = 2f;  // explosion et cercle maudit : disque de 150 px
        private const float MorganaCrestStep = 1.28f;   // un morceau de crete tous les 48 px

        private struct MorganaOneShot
        {
            public string Name;
            public Vector2 Pos;
            public float Age;
            public float Duration;
            public float Scale;
            public int Order;
            public int First; // premiere image jouee
        }

        private readonly MorganaFxLayer _morganaDangerFx = new MorganaFxLayer("MorganaDangerFx");
        private readonly MorganaFxLayer _morganaStrikeLayer = new MorganaFxLayer("MorganaStrikeFx");
        private readonly List<MorganaOneShot> _morganaOneShots = new List<MorganaOneShot>(12);

        /// <summary>Animation jouee une seule fois : eclat, explosion, apparition.</summary>
        private void PlayMorganaFx(string name, Vector2 pos, float scale, float duration, int order, int firstFrame = 0)
        {
            _morganaOneShots.Add(new MorganaOneShot { Name = name, Pos = pos, Scale = scale, Duration = duration, Order = order, First = firstFrame });
        }

        private void DrawMorganaOneShots(float udt)
        {
            for (int i = _morganaOneShots.Count - 1; i >= 0; i--)
            {
                MorganaOneShot fx = _morganaOneShots[i];
                float p = fx.Age / fx.Duration;
                if (p >= 1f) { _morganaOneShots.RemoveAt(i); continue; }
                int count = MorganaFxArt.Frames(fx.Name).Length - fx.First;
                _morganaStrikeLayer.Draw(MorganaFxArt.Get(fx.Name, fx.First + Mathf.FloorToInt(p * count)), fx.Pos, 0f, fx.Scale, WithAlpha(Color.white, Mathf.Clamp01((1f - p) * 5f)), fx.Order);
                fx.Age += udt;
                _morganaOneShots[i] = fx;
            }
        }

        private void SetMorganaOrbFrame(MorganaOrb o)
        {
            if (o.Sr == null) return;
            Sprite sp = o.IsLance
                ? MorganaFxArt.Loop("lance", o.Age, 14f)
                : MorganaFxArt.Loop("orbe", o.Age, 16f);
            if (sp != null) o.Sr.sprite = sp;
        }

        // ---------------------------------------------------------- CERCLES ET COMETES

        private void DrawMorganaCircleWarnArt(MorganaCurseCircle c, float prog, float edge)
        {
            float k = c.Radius / MorganaZoneArtRadius;
            Color tint = WithAlpha(Color.Lerp(MorganaDangerRed, MorganaDangerEdge, 0.30f + 0.70f * prog), edge);
            _morganaDangerFx.Draw(MorganaFxArt.Get("cercle_maudit"), c.Pos, _morganaAnimT * 34f + c.Pos.x * 40f, k, tint, -9929);
        }

        private void DrawMorganaComet(Vector2 head, Vector2 fall)
        {
            float angle = Mathf.Atan2(fall.y, fall.x) * Mathf.Rad2Deg - 90f;
            _morganaDangerFx.Draw(MorganaFxArt.Loop("comete", _morganaAnimT, 14f), head, angle, 1f, Color.white, 5430);
        }

        private void DrawMorganaExplosion(MorganaCurseCircle c, float progress)
        {
            // Disque plein (images 0 a 3) tant que la zone tue ; le reste est joue une fois le danger passe
            int frame = progress < 0.16f ? 0 : (progress < 0.40f ? 1 : (progress < 0.70f ? 2 : 3));
            _morganaDangerFx.Draw(MorganaFxArt.Get("explosion", frame), c.Pos, 0f, c.Radius / MorganaZoneArtRadius, Color.white, 5430);
        }

        // ---------------------------------------------------------- RAYONS ET ONDE

        private void DrawMorganaBeamArt(Vector2 origin, Vector2 dir, float length, int index, float visible)
        {
            const float start = 0.4f;
            _morganaDangerFx.Strip(MorganaFxArt.Loop("rayon", _morganaAnimT + index * 0.13f, 18f), origin + dir * start, dir, length - start, 1f, WithAlpha(Color.white, visible), 5430);
            _morganaDangerFx.Draw(MorganaFxArt.Loop("rayon_source", _morganaAnimT + index * 0.07f, 14f), origin, 0f, 1f, WithAlpha(Color.white, visible), 5436);
            // Bout du rayon : une gerbe au lieu d'une coupure nette
            _morganaDangerFx.Draw(MorganaFxArt.Loop("rayon_source", _morganaAnimT + index * 0.11f, 18f), origin + dir * length, 0f, 0.75f, WithAlpha(Color.white, visible), 5435);
        }

        // Crete de flammes, morceau par morceau : les deux passages restent vides
        private void DrawMorganaWaveCrest(Vector2 center, float radius, float a0, float a1)
        {
            float arc = (a1 - a0) * radius;
            float show = Mathf.InverseLerp(1.0f, 2.0f, radius); // trop serree pres de Morgana : la zone rouge suffit
            if (arc <= 0.2f) return;
            int count = Mathf.Max(1, Mathf.RoundToInt(arc / MorganaCrestStep));
            float stretch = arc / count / MorganaCrestStep;
            for (int i = 0; i < count; i++)
            {
                float a = Mathf.Lerp(a0, a1, (i + 0.5f) / count);
                Vector2 pos = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                _morganaDangerFx.Draw(MorganaFxArt.Get("onde_crete", Mathf.FloorToInt(_morganaAnimT * 14f)), pos, a * Mathf.Rad2Deg - 90f, new Vector2(stretch, 1f), WithAlpha(Color.white, show), -9928);
            }
        }

        // ---------------------------------------------------------- CRISTAUX

        private string GetMorganaCrystalArt() => "cristal" + MorganaFxArt.ThemeSuffix(_morganaIsNgPlusDuel ? _morganaThemeScenario.ToString() : "");

        private void BreakMorganaCrystals(int broken)
        {
            for (int i = 0; i < broken; i++)
            {
                int idx = _morganaShieldSeals + i;
                if (idx < 0 || idx >= _morganaCrystalGos.Count || _morganaCrystalGos[idx] == null) continue;
                PlayMorganaFx("cristal_brise", _morganaCrystalGos[idx].transform.position, 1.25f, 0.55f, 5514);
            }
        }
    }
}

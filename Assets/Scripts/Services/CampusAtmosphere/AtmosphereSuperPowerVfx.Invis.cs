using UnityEngine;

namespace CrimsonCampus
{
    internal sealed partial class AtmosphereSuperPowerVfx
    {
        // Ethereal Invisibility palette (moonlight opal & pale turquoise)
        private static readonly Color OpalDecoyTint = new Color(0.84f, 0.96f, 0.98f, 0.62f);
        private static readonly Color OpalPearl = new Color(0.973f, 0.980f, 0.988f, 1f);      // #f8fafc
        private static readonly Color OpalSilver = new Color(0.886f, 0.910f, 0.941f, 1f);     // #e2e8f0
        private static readonly Color OpalTurquoise = new Color(0.600f, 0.965f, 0.894f, 1f);  // #99f6e4

        public void SpawnInvisMistWisp(Vector2 pos, Color tint)
        {
            _ctx.EnsureContainers();
            Color safeTint = new Color(tint.r, tint.g, tint.b, 1f);
            float baseAlpha = Mathf.Clamp(tint.a > 0.01f ? tint.a : 0.48f, 0.42f, 0.58f);
            float life = Random.Range(0.46f, 0.72f);

            TransientParticle p = _fx.AcquireParticle();
            p.Sr = _ctx.AcquireTransientRenderer("InvisMistWisp", VfxSpriteAtlas.GetEtherWispSprite(Random.Range(0, 2)), 5602);
            CrimsonHdrMaterials.ApplySubtleRim(p.Sr);
            p.Kind = TransientKind.RuneFragment;
            p.ScaleMode = ScaleCurve.EaseOut;
            p.Pos = pos + new Vector2(Random.Range(-0.24f, 0.24f), Random.Range(0.02f, 0.34f));
            p.Vel = new Vector2(Random.Range(-0.24f, 0.24f), Random.Range(0.42f, 0.88f));
            p.Drag = 1.25f;
            p.TurbulenceAmp = 1.15f;
            p.TurbulenceFreq = Random.Range(3.2f, 4.4f);
            p.RotSpeed = Random.Range(-28f, 28f);
            p.Phase = Random.Range(0f, Mathf.PI * 2f);
            p.Life = life;
            p.MaxLife = life;
            p.StartScale = Random.Range(0.55f, 0.82f);
            p.EndScale = p.StartScale * Random.Range(1.20f, 1.45f);
            p.UseMidColor = true;
            p.StartColor = PixelDraw.Alpha(Color.Lerp(safeTint, OpalPearl, 0.30f), baseAlpha);
            p.MidColor = PixelDraw.Alpha(Color.Lerp(safeTint, OpalTurquoise, 0.28f), baseAlpha * 0.58f);
            p.EndColor = PixelDraw.Alpha(safeTint, 0f);
            _fx.AddTransientParticle(p);
        }

        public void SpawnInvisDecoyFade(Sprite sprite, Vector3 worldPos, bool flipX)
        {
            _ctx.EnsureContainers();
            _fx.SpawnAfterimage(sprite, worldPos, flipX, OpalDecoyTint, 0.85f, 5596, null, 0f, PixelDraw.Alpha(OpalTurquoise, 0f));

            // Discreet soft opal halo around the left-behind silhouette with subtle HDR rim
            TransientParticle halo = _fx.AcquireParticle();
            halo.Sr = _ctx.AcquireTransientRenderer("InvisDecoyHalo", VfxSpriteAtlas.GetSoftGlowSprite("invis_decoy_bloom", OpalTurquoise, 64), 5594);
            CrimsonHdrMaterials.ApplySubtleRim(halo.Sr);
            halo.Kind = TransientKind.RuneFragment;
            halo.ScaleMode = ScaleCurve.EaseOut;
            halo.Pos = new Vector2(worldPos.x, worldPos.y + 0.48f);
            halo.Vel = Vector2.up * 0.18f;
            halo.Drag = 1.40f;
            halo.Life = 0.54f;
            halo.MaxLife = 0.54f;
            halo.StartScale = 0.92f;
            halo.EndScale = 1.90f;
            halo.UseMidColor = true;
            halo.StartColor = PixelDraw.Alpha(OpalSilver, 0.36f);
            halo.MidColor = PixelDraw.Alpha(OpalTurquoise, 0.22f);
            halo.EndColor = PixelDraw.Alpha(OpalTurquoise, 0f);
            _fx.AddTransientParticle(halo);

            // 6 slender rising lunar wisps drifting upward from the decoy silhouette
            for (int i = 0; i < 6; i++)
            {
                float frac = i / 5f;
                float life = Random.Range(0.68f, 1.02f);
                TransientParticle w = _fx.AcquireParticle();
                w.Sr = _ctx.AcquireTransientRenderer("DecoyEtherWisp", VfxSpriteAtlas.GetEtherWispSprite(i & 1), 5605);
                CrimsonHdrMaterials.ApplyGlow(w.Sr);
                w.Kind = TransientKind.RuneFragment;
                w.ScaleMode = ScaleCurve.EaseOut;
                w.Pos = new Vector2(
                    worldPos.x + Mathf.Lerp(-0.32f, 0.32f, frac) + Random.Range(-0.08f, 0.08f),
                    worldPos.y + Random.Range(0.14f, 0.98f));
                w.Vel = new Vector2(Random.Range(-0.26f, 0.26f), Random.Range(0.85f, 1.52f));
                w.Drag = 1.25f;
                w.TurbulenceAmp = 1.45f;
                w.TurbulenceFreq = Random.Range(3.2f, 4.4f);
                w.RotSpeed = Random.Range(-36f, 36f);
                w.Phase = Random.Range(0f, Mathf.PI * 2f);
                w.Life = life;
                w.MaxLife = life;
                w.StartScale = Random.Range(0.58f, 0.86f);
                w.EndScale = Random.Range(0.96f, 1.28f);
                w.UseMidColor = true;
                w.StartColor = PixelDraw.Alpha(OpalPearl, 0.72f);
                w.MidColor = PixelDraw.Alpha((i & 1) == 0 ? OpalSilver : OpalTurquoise, 0.48f);
                w.EndColor = PixelDraw.Alpha(OpalTurquoise, 0f);
                _fx.AddTransientParticle(w);
            }
        }

        public void SpawnInvisRematerializeConverge(Vector2 targetPos)
        {
            _ctx.EnsureContainers();
            const int count = 5;
            float baseAngle = Random.Range(0f, Mathf.PI * 2f);

            for (int i = 0; i < count; i++)
            {
                float angle = baseAngle + i * (Mathf.PI * 2f / count) + Random.Range(-0.20f, 0.20f);
                float radius = Random.Range(1.28f, 1.52f);
                float life = Random.Range(0.40f, 0.48f);
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 startPos = targetPos + dir * radius;
                float speed = radius / (life * 0.78f);
                bool isSpark = (i & 1) == 1;

                TransientParticle p = _fx.AcquireParticle();
                Sprite sp = isSpark
                    ? VfxSpriteAtlas.GetSparkleSprite(0)
                    : VfxSpriteAtlas.GetEtherWispSprite((i >> 1) & 1);
                p.Sr = _ctx.AcquireTransientRenderer("InvisConvergeWisp", sp, 5606);
                CrimsonHdrMaterials.ApplyGlow(p.Sr);
                p.Kind = isSpark ? TransientKind.Sparkle : TransientKind.RuneFragment;
                p.ScaleMode = ScaleCurve.BellPulse;
                p.Pos = startPos;
                p.Vel = -dir * speed;
                p.Drag = 1.15f;
                p.RotSpeed = isSpark ? Random.Range(-90f, 90f) : Random.Range(-55f, 55f);
                p.Phase = Random.Range(0f, Mathf.PI * 2f);
                p.Life = life;
                p.MaxLife = life;
                p.StartScale = isSpark ? Random.Range(0.54f, 0.72f) : Random.Range(0.58f, 0.78f);
                p.EndScale = 0.20f;
                p.UseMidColor = true;
                p.StartColor = PixelDraw.Alpha(OpalTurquoise, 0.28f);
                p.MidColor = PixelDraw.Alpha(OpalPearl, 0.86f);
                p.EndColor = PixelDraw.Alpha(OpalSilver, 0f);
                _fx.AddTransientParticle(p);
            }
        }

        public void SpawnInvisExitBurst(Vector2 pos)
        {
            _ctx.EnsureContainers();

            // 1 small crisp opal-pearl halo
            TransientParticle halo = _fx.AcquireParticle();
            halo.Sr = _ctx.AcquireTransientRenderer("InvisExitHalo", VfxSpriteAtlas.GetPixelHaloSprite("invis_exit_halo", OpalPearl, 32), 5604);
            CrimsonHdrMaterials.ApplySubtleRim(halo.Sr);
            halo.Kind = TransientKind.RuneFragment;
            halo.ScaleMode = ScaleCurve.EaseOut;
            halo.Pos = pos;
            halo.Vel = Vector2.zero;
            halo.RotSpeed = 42f;
            halo.Life = 0.28f;
            halo.MaxLife = 0.28f;
            halo.StartScale = 0.55f;
            halo.EndScale = 1.35f;
            halo.UseMidColor = true;
            halo.StartColor = PixelDraw.Alpha(OpalPearl, 0.72f);
            halo.MidColor = PixelDraw.Alpha(OpalSilver, 0.42f);
            halo.EndColor = PixelDraw.Alpha(OpalTurquoise, 0f);
            _fx.AddTransientParticle(halo);

            // 4 fine radiating opal wisps
            const int wispCount = 4;
            float baseAngle = Random.Range(0f, Mathf.PI * 2f);
            for (int i = 0; i < wispCount; i++)
            {
                float angle = baseAngle + i * (Mathf.PI * 0.5f) + Random.Range(-0.22f, 0.22f);
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float life = Random.Range(0.36f, 0.50f);

                TransientParticle w = _fx.AcquireParticle();
                w.Sr = _ctx.AcquireTransientRenderer("InvisExitWisp", VfxSpriteAtlas.GetEtherWispSprite(i & 1), 5606);
                CrimsonHdrMaterials.ApplyGlow(w.Sr);
                w.Kind = TransientKind.RuneFragment;
                w.ScaleMode = ScaleCurve.EaseOut;
                w.Pos = pos + dir * 0.18f;
                w.Vel = dir * Random.Range(1.55f, 2.25f) + Vector2.up * 0.35f;
                w.Drag = 2.60f;
                w.TurbulenceAmp = 0.90f;
                w.TurbulenceFreq = Random.Range(3.4f, 4.6f);
                w.RotSpeed = Random.Range(-48f, 48f);
                w.Phase = Random.Range(0f, Mathf.PI * 2f);
                w.Life = life;
                w.MaxLife = life;
                w.StartScale = Random.Range(0.54f, 0.74f);
                w.EndScale = Random.Range(0.88f, 1.12f);
                w.UseMidColor = true;
                w.StartColor = PixelDraw.Alpha(OpalPearl, 0.74f);
                w.MidColor = PixelDraw.Alpha(OpalTurquoise, 0.46f);
                w.EndColor = PixelDraw.Alpha(OpalSilver, 0f);
                _fx.AddTransientParticle(w);
            }
        }

        public void SpawnConfusionCue(Vector2 pos)
        {
            _ctx.EnsureContainers();
            Vector2 markPos = pos + Vector2.up * 0.28f;

            _fx.SpawnCue(
                VfxSpriteAtlas.GetPixelHaloSprite("confusion_opal_halo", OpalTurquoise, 32),
                markPos,
                Vector2.up * 0.45f,
                0f,
                0.28f,
                0.95f,
                1.15f,
                30f,
                PixelDraw.Alpha(OpalSilver, 0.48f),
                PixelDraw.Alpha(OpalTurquoise, 0f),
                0.32f,
                5715
            );

            TransientParticle q = _fx.AcquireParticle();
            q.Sr = _ctx.AcquireTransientRenderer("ConfusionMark", VfxSpriteAtlas.GetConfusionMarkSprite(), 5720);
            q.Kind = TransientKind.RuneFragment;
            q.ScaleMode = ScaleCurve.PopOut;
            q.Pos = markPos;
            q.Vel = new Vector2(Random.Range(-0.10f, 0.10f), 0.72f);
            q.Drag = 1.35f;
            q.TurbulenceAmp = 0.42f;
            q.TurbulenceFreq = 4.2f;
            q.Phase = Random.Range(0f, Mathf.PI * 2f);
            q.Life = 0.95f;
            q.MaxLife = 0.95f;
            q.StartScale = 1.05f;
            q.EndScale = 0.80f;
            q.UseMidColor = true;
            q.StartColor = OpalSilver;
            q.MidColor = OpalTurquoise;
            q.EndColor = PixelDraw.Alpha(OpalTurquoise, 0f);
            _fx.AddTransientParticle(q);
        }
    }
}

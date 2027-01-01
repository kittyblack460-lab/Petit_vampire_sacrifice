using UnityEngine;

namespace CrimsonCampus
{
    internal sealed partial class AtmosphereAmbientLife
    {
        // Pre-parsed cached palette colors (zero per-frame string/hex allocations)
        private static readonly Color FireflyNormalTint = new Color(1f, 0.98f, 0.90f, 1f);
        private static readonly Color FireflyMoonTint = new Color(0.992f, 0.643f, 0.686f, 1f);
        private static readonly Color MistNightViolet = new Color(0.357f, 0.227f, 0.510f, 1f);
        private static readonly Color MistNightSilver = new Color(0.520f, 0.500f, 0.840f, 1f);
        private static readonly Color MistMoonCrimson = new Color(0.745f, 0.071f, 0.235f, 1f);
        private static readonly Color PetalMoonTint = new Color(0.957f, 0.247f, 0.369f, 1f);
        private static readonly Color EmberHotCore = new Color(1f, 0.984f, 0.922f, 1f);
        private static readonly Color EmberMidFlame = new Color(0.976f, 0.451f, 0.086f, 1f);
        private static readonly Color EmberDarkAsh = new Color(0.745f, 0.071f, 0.235f, 1f);

        internal void UpdateFireflies(float dt, Vector2 cameraPos, Vector2 viewHalf)
        {
            int vfxLvl = CrimsonVfxSettings.VfxLevel;
            Color moodTint = Color.Lerp(FireflyNormalTint, FireflyMoonTint, _ctx.BloodMoonBlend * 0.62f);
            float time = _ctx.Time;
            float highBoost = vfxLvl >= CrimsonVfxSettings.LevelHigh ? 1.12f : 1f;

            for (int i = _fireflies.Count - 1; i >= 0; i--)
            {
                LampFirefly ff = _fireflies[i];
                if (ff.Sr == null)
                {
                    _fireflies.RemoveAt(i);
                    continue;
                }

                bool visible = CrimsonVfxSettings.AllowAmbientEmitterTick(i);
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
                // Les lucioles des lampes restent dans leur orbite. Garder les errantes
                // actives hors champ pour qu'elles puissent revenir dans la vue.
                if (!ff.IsAmbientWanderer && (Mathf.Abs(ff.Anchor.x - cameraPos.x) > viewHalf.x + 2.5f
                    || Mathf.Abs(ff.Anchor.y - cameraPos.y) > viewHalf.y + 2.5f))
                    visible = false;
#endif
                if (ff.Sr.enabled != visible) ff.Sr.enabled = visible;
                if (!visible) continue;

                if (ff.IsAmbientWanderer)
                {
                    // Gentle curling wander instead of rigid straight drift
                    float curl = Mathf.Sin(time * 0.65f + ff.Phase) * 0.35f;
                    ff.Anchor.x += (ff.WanderVel.x + curl * 0.4f) * dt;
                    ff.Anchor.y += (ff.WanderVel.y + Mathf.Cos(time * 0.52f + ff.Phase) * 0.25f) * dt;

                    // Keep ambient fireflies gently around the active camera region
                    if (Mathf.Abs(ff.Anchor.x - cameraPos.x) > 22f)
                        ff.Anchor.x = Mathf.Clamp(cameraPos.x + (ff.Anchor.x > cameraPos.x ? -19f : 19f), 4f, WorldConfig.WorldW - 4f);
                    if (Mathf.Abs(ff.Anchor.y - cameraPos.y) > 15f)
                        ff.Anchor.y = Mathf.Clamp(cameraPos.y + (ff.Anchor.y > cameraPos.y ? -13f : 13f), 4f, WorldConfig.WorldH - 4f);
                }

                ff.Angle += ff.AngularSpeed * dt;
                // Organic figure-8 / Lissajous modulation around base orbit
                float bob = Mathf.Sin(time * ff.BobSpeed + ff.Phase) * 0.16f
                          + Mathf.Sin(time * ff.BobSpeed * 0.47f + ff.Phase * 1.9f) * 0.08f;
                float x = ff.Anchor.x + Mathf.Cos(ff.Angle) * ff.OrbitRx + Mathf.Sin(ff.Angle * 2f + ff.Phase) * (ff.OrbitRx * 0.18f);
                float y = ff.Anchor.y + Mathf.Sin(ff.Angle) * ff.OrbitRy + bob;
                ff.Sr.transform.position = new Vector3(x, y, 0f);

                // Bioluminescent organic blink: soft slow glow + crisp bright flash peak
                float primaryWave = 0.5f + 0.5f * Mathf.Sin(time * ff.TwinkleSpeed + ff.Phase);
                float harmonicWave = 0.5f + 0.5f * Mathf.Sin(time * ff.TwinkleSpeed * 0.41f + ff.Phase * 2.3f);
                float twinkle = Mathf.Clamp01(Mathf.Pow(primaryWave, 1.75f) * 0.72f + harmonicWave * 0.28f);

                float alpha = Mathf.Clamp01(Mathf.Lerp(0.24f, 0.98f, twinkle) * highBoost);
                float scale = ff.BaseScale * Mathf.Lerp(0.68f, 1.20f, twinkle);
                if (_fireflyV2 != null)
                {
                    // Le halo grandit dans l'image elle-meme : la taille ne bouge presque plus
                    int pulse = twinkle < 0.30f ? 0 : (twinkle < 0.62f ? 1 : 2);
                    ff.Sr.sprite = _fireflyV2[Mathf.Min(pulse, _fireflyV2.Length - 1)];
                    scale = ff.BaseScale * 0.92f;
                }
                ff.Sr.transform.localScale = Vector3.one * scale;
                ff.Sr.color = new Color(moodTint.r, moodTint.g, moodTint.b, alpha);
            }
        }

        internal void UpdateMistWisps(float dt, Vector2 cameraPos)
        {
            const float wrapHalfW = 24f;
            const float wrapHalfH = 15f;

            int vfxLvl = CrimsonVfxSettings.VfxLevel;
            Color mistColor = Color.Lerp(_mistV2 != null ? MistNightSilver : MistNightViolet, MistMoonCrimson, _ctx.BloodMoonBlend * 0.80f);
            float time = _ctx.Time;
            float speedBoost = 1f + _ctx.BloodMoonBlend * 0.38f;
            float alphaMult = vfxLvl >= CrimsonVfxSettings.LevelHigh ? 1.18f : (vfxLvl == CrimsonVfxSettings.LevelLow ? 0.65f : 1f);
            float flatten = 1f;
            if (_mistV2 != null)
            {
                alphaMult *= 1.45f;
                flatten = 0.86f;
            }

            for (int i = _mistWisps.Count - 1; i >= 0; i--)
            {
                MistWisp m = _mistWisps[i];
                if (m.Sr == null)
                {
                    _mistWisps.RemoveAt(i);
                    continue;
                }

                bool visible = (!_worldV2 || DuelMist) && CrimsonVfxSettings.AllowAmbientEmitterTick(i); // map v2 : CampusLowMist, jamais autour du vampire
                if (m.Sr.enabled != visible) m.Sr.enabled = visible;
                if (!visible) continue;

                float gust = 1f + Mathf.Sin(time * 0.35f + m.Phase) * 0.22f;
                m.Pos.x += m.SpeedX * speedBoost * gust * dt;
                m.Pos.y += Mathf.Sin(time * 0.28f + m.Phase * 1.4f) * 0.08f * dt;

                // Soft wrap relative to camera viewport so mist drifts continuously wherever the player goes
                if (m.Pos.x > cameraPos.x + wrapHalfW) m.Pos.x = cameraPos.x - wrapHalfW + 0.5f;
                else if (m.Pos.x < cameraPos.x - wrapHalfW) m.Pos.x = cameraPos.x + wrapHalfW - 0.5f;

                if (m.Pos.y > cameraPos.y + wrapHalfH) m.Pos.y = cameraPos.y - wrapHalfH + 0.5f;
                else if (m.Pos.y < cameraPos.y - wrapHalfH) m.Pos.y = cameraPos.y + wrapHalfH - 0.5f;

                float bobY = Mathf.Sin(time * m.BobSpeed + m.Phase) * m.BobAmp;
                m.Sr.transform.position = new Vector3(m.Pos.x, m.Pos.y + bobY, 0f);

                float breathX = 1f + Mathf.Sin(time * 0.42f + m.Phase) * 0.08f;
                float breathY = 1f + Mathf.Cos(time * 0.36f + m.Phase * 1.3f) * 0.06f;
                m.Sr.transform.localScale = new Vector3(m.BaseScale.x * breathX, m.BaseScale.y * breathY * flatten, 1f);

                // Smoothly fade near wrap boundaries to prevent any pop
                float edgeX = 1f - Mathf.Clamp01((Mathf.Abs(m.Pos.x - cameraPos.x) - (wrapHalfW - 5.5f)) / 5.5f);
                float edgeY = 1f - Mathf.Clamp01((Mathf.Abs(m.Pos.y - cameraPos.y) - (wrapHalfH - 4.5f)) / 4.5f);
                float pulse = 0.88f + 0.12f * Mathf.Sin(time * 0.7f + m.Phase);
                float alpha = Mathf.Clamp01(m.BaseAlpha * (1f + _ctx.BloodMoonBlend * 0.36f) * edgeX * edgeY * pulse * alphaMult);
                m.Sr.color = new Color(mistColor.r, mistColor.g, mistColor.b, alpha);
            }
        }

        internal void UpdateSakuraSystem(float dt, Vector2 cameraPos)
        {
            int vfxLvl = CrimsonVfxSettings.VfxLevel;
            int maxPetals = vfxLvl <= CrimsonVfxSettings.LevelOff ? 0
                : (vfxLvl == CrimsonVfxSettings.LevelLow ? Mathf.Max(4, MaxSakuraPetals / 2) : MaxSakuraPetals);
            float time = _ctx.Time;
            // Shared campus-wide gentle wind gust wave
            float campusGust = 0.32f + 0.48f * Mathf.Sin(time * 0.58f) + 0.22f * Mathf.Sin(time * 1.37f);

            // Spawn from cherry trees near camera
            if (maxPetals > 0)
            {
                for (int i = 0; i < _cherryTreePoints.Count; i++)
                {
                    EmitterPoint ep = _cherryTreePoints[i];
                    ep.Timer -= dt;
                    if (ep.Timer > 0f) continue;

                    ep.Timer = Random.Range(0.40f, 0.88f) * (vfxLvl == CrimsonVfxSettings.LevelLow ? 1.65f : (vfxLvl >= CrimsonVfxSettings.LevelHigh ? 0.80f : 1f));
                    if (_sakuraPetals.Count >= maxPetals) continue;
                    if ((ep.Pos - cameraPos).sqrMagnitude > 28f * 28f) continue;

                    Sprite sp = _petalV2 != null ? _petalV2[0] : VfxSpriteAtlas.GetSakuraPetalSprite(Random.Range(0, 3));
                    SpriteRenderer sr = _ctx.AcquireAmbientRenderer("SakuraPetal", sp, 4200);
                    Vector2 spawnPos = ep.Pos + new Vector2(Random.Range(-1.35f, 1.35f), Random.Range(0.95f, 2.35f));
                    sr.transform.position = new Vector3(spawnPos.x, spawnPos.y, 0f);

                    float life = Random.Range(3.2f, 5.4f);
                    AmbientParticle p = AcquireAmbientParticle();
                    p.Sr = sr;
                    p.Pos = spawnPos;
                    p.Vel = new Vector2(Random.Range(0.45f, 1.20f), Random.Range(-0.88f, -0.42f));
                    if (_petalV2 != null) p.Vel.x *= CampusWind.Direction * 0.7f;
                    p.Life = life;
                    p.MaxLife = life;
                    p.Phase = Random.Range(0f, Mathf.PI * 2f);
                    p.SwayAmp = Random.Range(0.48f, 1.12f);
                    p.SwayFreq = Random.Range(1.7f, 3.2f);
                    p.RotSpeed = Random.Range(-105f, 105f);
                    p.TumbleSpeed = Random.Range(3.2f, 6.2f);
                    p.BaseScale = Random.Range(0.72f, 1.10f);
                    p.BaseColor = Color.Lerp(Color.white, PetalMoonTint, _ctx.BloodMoonBlend * 0.52f);
                    _sakuraPetals.Add(p);
                }
            }

            // Update active drifting sakura petals
            for (int i = _sakuraPetals.Count - 1; i >= 0; i--)
            {
                AmbientParticle p = _sakuraPetals[i];
                p.Life -= dt;
                if (maxPetals == 0 || p.Life <= 0f || p.Sr == null)
                {
                    _ctx.ReleaseAmbientRenderer(p.Sr);
                    RecycleAmbientParticle(p);
                    _sakuraPetals.RemoveAt(i);
                    continue;
                }

                float age = p.MaxLife - p.Life;
                float t = age / p.MaxLife;
                float breeze = Mathf.Sin(time * p.SwayFreq + p.Phase) * p.SwayAmp
                    + (_petalV2 != null ? CampusWind.Direction * CampusWind.GustAt(p.Pos) * 1.3f : campusGust * 0.45f); // map v2 : la rafale qui plie l'arbre emporte ses petales

                p.Pos.x += (p.Vel.x * (1f + _ctx.BloodMoonBlend * 0.32f) + breeze) * dt;
                p.Pos.y += (p.Vel.y + Mathf.Cos(time * p.SwayFreq * 0.72f + p.Phase) * 0.28f) * dt;

                Transform tr = p.Sr.transform;
                tr.position = new Vector3(p.Pos.x, p.Pos.y, 0f);
                tr.Rotate(0f, 0f, p.RotSpeed * dt);

                // 3D-like pixel petal flutter tumble on X scale
                float flutter = 0.28f + 0.72f * Mathf.Abs(Mathf.Cos(age * p.TumbleSpeed + p.Phase));
                if (_petalV2 != null)
                {
                    // 6 images d'un petale qui se retourne, au lieu d'un petale aplati
                    int frame = (int)Mathf.Repeat(age * p.TumbleSpeed * 1.3f + p.Phase, _petalV2.Length) % _petalV2.Length;
                    p.Sr.sprite = _petalV2[frame];
                    tr.localScale = new Vector3(p.BaseScale * 1.15f, p.BaseScale * 1.15f, 1f);
                }
                else
                {
                    tr.localScale = new Vector3(p.BaseScale * flutter, p.BaseScale, 1f);
                }

                float fadeIn = Mathf.Clamp01(t / 0.14f);
                float fadeOut = Mathf.Clamp01((1f - t) / 0.26f);
                Color c = p.BaseColor;
                c.a = fadeIn * fadeOut * 0.92f;
                p.Sr.color = c;
            }
        }

        /// <summary>Duel de Morgana : les braseros brulent en violet, sans etincelles orange.</summary>
        internal bool BraziersCold;

        internal void UpdateBrazierEmbers(float dt, Vector2 cameraPos)
        {
            int vfxLvl = CrimsonVfxSettings.VfxLevel;
            int maxEmbers = vfxLvl <= CrimsonVfxSettings.LevelOff || BraziersCold ? 0
                : (vfxLvl == CrimsonVfxSettings.LevelLow ? Mathf.Max(4, MaxBrazierEmbers / 2) : MaxBrazierEmbers);
            float time = _ctx.Time;

            // Spawn from braziers near camera
            if (maxEmbers > 0)
            {
                for (int i = 0; i < _brazierPoints.Count; i++)
                {
                    EmitterPoint ep = _brazierPoints[i];
                    ep.Timer -= dt;
                    if (ep.Timer > 0f) continue;

                    ep.Timer = Random.Range(0.20f, 0.50f) * Mathf.Lerp(1f, 0.75f, _ctx.BloodMoonBlend)
                        * (vfxLvl == CrimsonVfxSettings.LevelLow ? 1.65f : (vfxLvl >= CrimsonVfxSettings.LevelHigh ? 0.80f : 1f));
                    if (_brazierEmbers.Count >= maxEmbers) continue;
                    if ((ep.Pos - cameraPos).sqrMagnitude > 26f * 26f) continue;

                    int order = Mathf.RoundToInt(-ep.Pos.y * 100f) + 90;
                    SpriteRenderer sr = _ctx.AcquireAmbientRenderer("BrazierEmber", EnvArtV2.Fit("braise", i, VfxSpriteAtlas.GetEmberSprite()), order);
                    Vector2 spawnPos = ep.Pos + new Vector2(Random.Range(-0.24f, 0.24f), Random.Range(0.24f, 0.56f));
                    sr.transform.position = new Vector3(spawnPos.x, spawnPos.y, 0f);

                    float life = Random.Range(0.95f, 1.70f);
                    AmbientParticle p = AcquireAmbientParticle();
                    p.Sr = sr;
                    p.Pos = spawnPos;
                    p.Vel = new Vector2(Random.Range(-0.28f, 0.28f), Random.Range(1.05f, 1.95f));
                    p.Life = life;
                    p.MaxLife = life;
                    p.Phase = Random.Range(0f, Mathf.PI * 2f);
                    p.SwayAmp = Random.Range(0.38f, 0.82f);
                    p.SwayFreq = Random.Range(3.2f, 5.8f);
                    p.RotSpeed = 0f;
                    p.TumbleSpeed = Random.Range(11f, 18f);
                    p.BaseScale = Random.Range(0.55f, 0.96f);
                    p.BaseColor = EmberHotCore;
                    _brazierEmbers.Add(p);
                }
            }

            // Update active rising brazier embers with helical curl + 3-stage heat gradient
            for (int i = _brazierEmbers.Count - 1; i >= 0; i--)
            {
                AmbientParticle p = _brazierEmbers[i];
                p.Life -= dt;
                if (maxEmbers == 0 || p.Life <= 0f || p.Sr == null)
                {
                    _ctx.ReleaseAmbientRenderer(p.Sr);
                    RecycleAmbientParticle(p);
                    _brazierEmbers.RemoveAt(i);
                    continue;
                }

                float t = 1f - (p.Life / p.MaxLife);
                float curl = Mathf.Sin(time * p.SwayFreq + p.Phase) * p.SwayAmp
                           + Mathf.Cos(time * p.SwayFreq * 1.7f + p.Phase * 2f) * (p.SwayAmp * 0.3f);
                float rise = p.Vel.y * Mathf.Lerp(1.15f, 0.65f, t);
                p.Pos.x += (p.Vel.x + curl) * dt;
                p.Pos.y += rise * dt;

                Transform tr = p.Sr.transform;
                tr.position = new Vector3(p.Pos.x, p.Pos.y, 0f);

                // Subtle organic flame stretch + flicker
                float scale = Mathf.Lerp(p.BaseScale, p.BaseScale * 0.22f, t * t);
                float flicker = 0.86f + 0.14f * Mathf.Sin(time * p.TumbleSpeed + p.Phase);
                tr.localScale = new Vector3(scale * 0.92f, scale * 1.18f, 1f);

                // 3-stage heat gradient: white-hot core -> flame amber -> crimson ash
                Color c = t < 0.35f
                    ? Color.Lerp(EmberHotCore, EmberMidFlame, t / 0.35f)
                    : Color.Lerp(EmberMidFlame, EmberDarkAsh, (t - 0.35f) / 0.65f);
                c.a = Mathf.Clamp01((1f - t) * 1.30f) * flicker;
                p.Sr.color = c;
            }
        }
    }
}

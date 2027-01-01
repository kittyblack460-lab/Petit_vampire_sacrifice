using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private const int MaxPooledFxParticles = 96;
        private readonly Stack<ParticleFx> _fxParticlePool = new Stack<ParticleFx>(MaxPooledFxParticles);
        private readonly Dictionary<ParticleFx, float> _fxParticleBaseScales = new Dictionary<ParticleFx, float>(MaxPooledFxParticles);
        private Transform _fxParticleRoot;

        // =====================================================================
        // CLIN D'OEIL, PARTICULES, CAMERA & COLLISIONS
        // =====================================================================
        public void TriggerCharmPulse()
        {
            if (_touchMode || _pulseCooldown > 0f || !CanTriggerGameplayAction()) return;
            if (!IsCharmPulseUnlocked())
            {
                if (Time.unscaledTime >= _pulseLockToastCooldown)
                {
                    _pulseLockToastCooldown = Time.unscaledTime + 2.2f;
                    ShowToast(CrimsonLoc.Pick6(
                        $"Baiser verrouille : debloque Baiser de Charme ({GameCatalog.FormatNumber(CharmPulseUnlockCost)} Sang dans Grimoire)",
                        $"Kiss locked: unlock Charm Kiss ({GameCatalog.FormatNumber(CharmPulseUnlockCost)} Blood in Grimoire)",
                        $"Beso bloqueado: desbloquea Beso de Encanto ({GameCatalog.FormatNumber(CharmPulseUnlockCost)} Sangre en Grimorio)",
                        $"Kuss gesperrt: Schalte den Charme-Kuss frei ({GameCatalog.FormatNumber(CharmPulseUnlockCost)} Blut im Grimoire)",
                        $"Bacio bloccato: sblocca il Bacio di Fascino ({GameCatalog.FormatNumber(CharmPulseUnlockCost)} Sangue nel Grimorio)",
                        $"Beijo bloqueado: desbloqueie o Beijo de Charme ({GameCatalog.FormatNumber(CharmPulseUnlockCost)} Sangue no Grimorio)"));
                }
                return;
            }
            _pulseCooldown = _state.upgrades.Contains("fangs") ? 1.8f : 2.8f;
            _pulseWaveAlpha = 0.95f;
            StartCharmKissPose();
            _audio.Play("pulse");
            TriggerHapticCharmPulse();
            NotifyHudSlotTriggered(1);
            NotifyTutorialCharmPulseUsed();

            bool wavePlus = HasCharmWavePlus();
            float pulseRange = GetCharmAuraRadius() * 1.95f * (wavePlus ? 1.50f : 1.0f);
            float charmGain = 0.72f * (wavePlus ? 1.35f : 1.0f);
            _fx?.SpawnWinkWave(_playerPos, pulseRange);
            StartCharmWaveLight(_playerPos, pulseRange);
            if (wavePlus)
                TriggerHypnoWave(_playerPos, pulseRange);
            OnBossCharmPulseTriggered(_playerPos, pulseRange);
            OnMorganaCharmPulseTriggered(_playerPos);

            for (int i = _roamingGirls.Count - 1; i >= 0; i--)
            {
                GirlEntity g = _roamingGirls[i];
                if (Vector2.Distance(g.Pos, _playerPos) > pulseRange) continue;
                CalmPanickedGirl(g);
                g.CharmProgress += g.IsTeddyBearGirl ? (0.72f / TeddyCharmTimeMultiplier) : charmGain;
                float charmDelay = AtmosphereCharmVfx.GetWaveArrival(Vector2.Distance(g.Pos, _playerPos), pulseRange);
                if (g.CharmProgress >= 1f) CollectGirl(g, i, charmDelay);
                else
                {
                    _fx?.SpawnCharmBurst(g.Go.transform, g.Pos, 2, charmDelay);
                    AddCharmLight(g, charmDelay, 0.55f);
                }
            }
        }

        private void SpawnBurst(Vector2 pos, int count, Color color)
        {
            if (_sacrificeShow.Hides(pos)) return; // impact du sacrifice : rien ne cache le vampire
            int scaled = CrimsonVfxSettings.ScaleCount(count, 1);
            for (int i = 0; i < scaled; i++)
            {
                float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float spd = UnityEngine.Random.Range(1.2f, 3.0f);
                SpawnParticle(pos, new Vector2(Mathf.Cos(a) * spd, Mathf.Sin(a) * spd + 1.0f), UnityEngine.Random.Range(0.55f, 0.95f), color, ParticleKind.Spark, 0.75f);
            }
        }

        private ParticleFx AcquireFxParticle()
        {
            while (_fxParticlePool.Count > 0)
            {
                ParticleFx pooled = _fxParticlePool.Pop();
                if (pooled != null && pooled.Go != null && pooled.Sr != null)
                {
                    pooled.Go.SetActive(true);
                    return pooled;
                }
            }

            if (_fxParticleRoot == null)
            {
                GameObject root = new GameObject("PooledFxParticles");
                root.transform.SetParent(transform, false);
                _fxParticleRoot = root.transform;
            }

            GameObject go = new GameObject("FxParticle");
            go.transform.SetParent(_fxParticleRoot, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            return new ParticleFx
            {
                Go = go,
                Sr = sr
            };
        }

        private void ReleaseFxParticle(ParticleFx p)
        {
            if (p == null) return;
            if (p.Go == null || p.Sr == null)
            {
                _fxParticleBaseScales.Remove(p);
                return;
            }

            if (_fxParticlePool.Count < MaxPooledFxParticles)
            {
                p.Go.SetActive(false);
                _fxParticlePool.Push(p);
            }
            else
            {
                _fxParticleBaseScales.Remove(p);
                Destroy(p.Go);
            }
        }

        private void SpawnParticle(Vector2 pos, Vector2 vel, float life, Color color, ParticleKind kind, float scale)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled &&
                kind != ParticleKind.PerfectDodgeRing &&
                kind != ParticleKind.AscensionBeam)
            {
                return;
            }

            // Keep active list bounded so intense swarms stay rock-solid at 60fps
            if (_particles.Count >= MaxPooledFxParticles)
            {
                ReleaseFxParticle(_particles[0]);
                _particles.RemoveAt(0);
            }

            ParticleFx p = AcquireFxParticle();
            Transform tr = p.Go.transform;
            tr.position = new Vector3(pos.x, pos.y, 0f);
            tr.localRotation = Quaternion.identity;
            tr.localScale = Vector3.one * scale;

            SpriteRenderer sr = p.Sr;
            sr.flipX = false;
            sr.flipY = false;
            sr.color = Color.white;

            if (kind == ParticleKind.BloodOrb)
                sr.sprite = PixelSpriteFactory.GetBloodOrbSprite();
            else if (kind == ParticleKind.MiniBat)
                sr.sprite = PixelSpriteFactory.GetMiniBatParticleSprite();
            else if (kind == ParticleKind.FangBite)
            {
                sr.sprite = PixelSpriteFactory.GetFangBiteSprite();
                _fx?.SpawnFangBiteImpact(pos);
            }
            else if (kind == ParticleKind.PerfectDodgeRing)
            {
                sr.sprite = PixelSpriteFactory.GetPerfectDodgeRingSprite();
                sr.color = color;
                // Distinguish golden Perfect Dodge / Ascension ring from crimson Blood Shield Break
                if (color.g >= 0.60f)
                    _fx?.SpawnPerfectDodgeBurst(pos);
                else
                    _fx?.SpawnBloodShieldShatter(pos);
            }
            else if (kind == ParticleKind.AscensionBeam)
            {
                sr.sprite = PixelSpriteFactory.GetAscensionBeamSprite();
                sr.color = color;
                _fx?.SpawnAscensionClimax(pos);
            }
            else
            {
                // Etincelle teintee : les coeurs sont reserves aux yeux des etudiantes
                sr.sprite = VfxSpriteAtlas.GetSparkleSprite(1);
                sr.color = color;
            }

            sr.sortingOrder = kind == ParticleKind.PerfectDodgeRing || kind == ParticleKind.AscensionBeam ? 5600 : 6000;

            float clampedLife = Mathf.Max(0.05f, life);
            p.Pos = pos;
            p.Vel = vel;
            p.Life = clampedLife;
            p.MaxLife = clampedLife;
            p.Kind = kind;
            _fxParticleBaseScales[p] = Mathf.Max(0.1f, scale);
            _particles.Add(p);
        }

        private void SpawnFloatLabel(Vector2 worldPos, string text, Color col)
        {
            _floatLabels.Add(new FloatingLabel
            {
                WorldPos = worldPos,
                Text = text,
                Color = col,
                Life = 1.3f,
                MaxLife = 1.3f
            });
        }

        private void UpdateParticlesAndLabels(float dt)
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                ParticleFx p = _particles[i];
                p.Life -= dt;
                if (p.Life <= 0f || p.Go == null || p.Sr == null)
                {
                    ReleaseFxParticle(p);
                    _particles.RemoveAt(i);
                    continue;
                }

                float elapsed = p.MaxLife - p.Life;
                float prog = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, p.MaxLife));
                float baseScale = _fxParticleBaseScales.TryGetValue(p, out float bs) ? bs : 1f;
                Transform tr = p.Go.transform;

                if (p.Kind == ParticleKind.BloodOrb)
                {
                    // Brief outward burst followed by accelerating magnetic pull to the vampire
                    Vector2 target = _playerPos + Vector2.up * 0.6f;
                    if (prog < 0.22f)
                    {
                        p.Vel *= Mathf.Max(0f, 1f - 3.6f * dt);
                        p.Pos += p.Vel * dt;
                    }
                    else
                    {
                        float pull = Mathf.Lerp(5.5f, 15.5f, (prog - 0.22f) / 0.78f);
                        Vector2 prev = p.Pos;
                        p.Pos = Vector2.Lerp(p.Pos, target, Mathf.Min(1f, dt * pull));
                        Vector2 step = p.Pos - prev;
                        if (step.sqrMagnitude > 0.0001f)
                        {
                            float ang = Mathf.Atan2(step.y, step.x) * Mathf.Rad2Deg;
                            tr.localRotation = Quaternion.Euler(0f, 0f, ang);
                        }
                    }

                    float pulse = 0.92f + 0.16f * Mathf.Sin(elapsed * 22f);
                    float s = baseScale * Mathf.Lerp(1.08f, 0.52f, prog * prog) * pulse;
                    tr.localScale = new Vector3(s * 1.15f, s * 0.90f, 1f);
                }
                else if (p.Kind == ParticleKind.PerfectDodgeRing)
                {
                    float omt = 1f - prog;
                    float easeOut = 1f - omt * omt * omt;
                    tr.localScale = Vector3.one * Mathf.Lerp(0.50f, 3.35f, easeOut);
                    tr.Rotate(0f, 0f, -140f * dt);
                }
                else if (p.Kind == ParticleKind.AscensionBeam)
                {
                    float easeOut = 1f - (1f - prog) * (1f - prog);
                    float shimmer = 1f + 0.07f * Mathf.Sin(elapsed * 28f);
                    float wScale = Mathf.Lerp(2.0f, 0.30f, easeOut) * shimmer;
                    float hScale = Mathf.Lerp(1.1f, 2.95f, easeOut);
                    tr.localScale = new Vector3(wScale, hScale, 1f);
                }
                else if (p.Kind == ParticleKind.FangBite)
                {
                    // Snappy chomp squash-and-stretch
                    p.Vel *= Mathf.Max(0f, 1f - 3.2f * dt);
                    p.Pos += p.Vel * dt;
                    float sx = baseScale * (prog < 0.25f
                        ? Mathf.Lerp(1.18f, 0.92f, prog / 0.25f)
                        : Mathf.Lerp(0.92f, 0.78f, (prog - 0.25f) / 0.75f));
                    float sy = baseScale * (prog < 0.22f
                        ? Mathf.Lerp(1.22f, 0.58f, prog / 0.22f)
                        : Mathf.Lerp(0.58f, 0.86f, (prog - 0.22f) / 0.78f));
                    tr.localScale = new Vector3(sx, sy, 1f);
                }
                else
                {
                    p.Vel *= Mathf.Max(0f, 1f - 2.1f * dt);
                    p.Pos += p.Vel * dt;
                    if (p.Kind == ParticleKind.MiniBat)
                    {
                        p.Pos.y += Mathf.Sin(elapsed * 16f) * 0.65f * dt;
                        int batFrame = Mathf.FloorToInt(elapsed * 18f) & 1;
                        p.Sr.sprite = VfxSpriteAtlas.GetMiniBatSprite(batFrame);
                        p.Sr.flipX = p.Vel.x < -0.05f;
                        float s = baseScale * Mathf.Lerp(1.05f, 0.38f, prog);
                        tr.localScale = Vector3.one * s;
                    }
                    else if (p.Kind == ParticleKind.Spark)
                    {
                        p.Pos.x += Mathf.Sin(elapsed * 7.5f + p.Pos.y) * 0.42f * dt;
                        float pop = prog < 0.16f
                            ? Mathf.Lerp(0.40f, 1.16f, prog / 0.16f)
                            : Mathf.Lerp(1.16f, 0.48f, (prog - 0.16f) / 0.84f);
                        tr.localScale = Vector3.one * (baseScale * pop);
                    }
                }

                tr.position = new Vector3(p.Pos.x, p.Pos.y, 0f);

                // Hold early crispness then smooth ease-out alpha
                float alpha = prog < 0.35f
                    ? 1f
                    : Mathf.Clamp01(1f - Mathf.Pow((prog - 0.35f) / 0.65f, 1.35f));
                Color c = p.Sr.color;
                c.a = alpha;
                p.Sr.color = c;
            }

            for (int i = _floatLabels.Count - 1; i >= 0; i--)
            {
                FloatingLabel fl = _floatLabels[i];
                fl.Life -= dt;
                fl.WorldPos += Vector2.up * (1.6f * dt);
                if (fl.Life <= 0f) _floatLabels.RemoveAt(i);
            }

            UpdateVarehimPortals(dt);
            UpdateHypnoWave(dt);
        }
    }
}

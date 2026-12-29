using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // ARENE LUNAIRE VERROUILLEE & ANCRES D'ECLIPSE (PYLONES SCELLANT L'AUTEL)
        // - Rayon d'arene : 21.5u autour de l'Autel Cramoisi (43u de diametre)
        // - 3 moyens de briser une Ancre :
        //   1) Bat Dash au travers (instantane)
        //   2) Onde de Charme [A/ESPACE] a <= 7.5u (plafonne)
        //   3) La toucher : 0.25s dans son cercle
        // =====================================================================
        private const float MorganaArenaRadius = 21.5f;
        private const float MorganaAnchorCaptureRadius = 2.35f;
        private const float MorganaAnchorStandDuration = 0.25f;
        private const float MorganaAnchorCharmMaxRange = 7.5f;
        private const float MorganaAnchorCoreY = 0.95f;

        private sealed class MorganaEclipseAnchor
        {
            public GameObject Go;
            public SpriteRenderer RingSr;
            public float RingBaseScale;
            public SpriteRenderer ProgressSr;
            public SpriteRenderer CoreSr;
            public SpriteRenderer BeaconBeamSr;
            public SpriteRenderer PointerArrowSr;
            public GameObject TetherGo;
            public SpriteRenderer TetherSr;
            public float TetherLength;
            public Vector2 Pos;
            public float CaptureTimer;
            public float PulsePhase;
            public float SpawnAge;
            public bool Active;
            public int Index;
        }

        private readonly List<MorganaEclipseAnchor> _morganaAnchors = new List<MorganaEclipseAnchor>();
        private MorganaArenaSceneBuilder _morganaArenaScene;
        private bool _morganaAltarSealed;
        private float _morganaArenaWallFxCd;
        private float _morganaAnchorAngleSeed;

        private int GetMorganaAnchorCountForPhase(int phase)
        {
            if (_morganaIsNgPlusDuel)
            {
                if (phase >= 3) return 4;
                if (phase == 2) return 3;
                return 2;
            }
            return phase >= 3 ? 3 : 2;
        }

        private int CountActiveMorganaAnchors()
        {
            int count = 0;
            for (int i = 0; i < _morganaAnchors.Count; i++)
            {
                if (_morganaAnchors[i] != null && _morganaAnchors[i].Active)
                    count++;
            }
            return count;
        }

        private bool IsAltarSealedByMorganaAnchors()
        {
            return IsMorganaDuelActive() && (_morganaAltarSealed || CountActiveMorganaAnchors() > 0);
        }

        private void SpawnMorganaArenaVisuals()
        {
            DestroyMorganaArenaVisuals();
            GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);

            Vector2 center = WorldConfig.AltarPos;
            string themeKey = _morganaThemeScenario.ToString();

            if (_morganaArenaScene == null)
                _morganaArenaScene = new MorganaArenaSceneBuilder();
            _morganaArenaScene.Build(center, MorganaArenaRadius, themeKey, primary, secondary, accent);
            _fx?.SetBraziersCold(true);

            _morganaAltarSealed = true;
            _morganaArenaWallFxCd = 0f;
            _morganaAnchorAngleSeed = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        }

        private void DestroyMorganaArenaVisuals()
        {
            ClearMorganaEclipseAnchors();
            if (_morganaArenaScene != null)
                _morganaArenaScene.Destroy();
            _fx?.SetBraziersCold(false);
            _morganaAltarSealed = false;
        }

        private void ClearMorganaEclipseAnchors()
        {
            for (int i = 0; i < _morganaAnchors.Count; i++)
            {
                MorganaEclipseAnchor a = _morganaAnchors[i];
                if (a == null) continue;
                if (a.Go != null) Destroy(a.Go);
                if (a.TetherGo != null) Destroy(a.TetherGo);
            }
            _morganaAnchors.Clear();
        }

        private void SpawnMorganaEclipseAnchorsForPhase(int phase)
        {
            ClearMorganaEclipseAnchors();
            int count = GetMorganaAnchorCountForPhase(phase);
            if (count <= 0)
            {
                _morganaAltarSealed = false;
                return;
            }

            _morganaAltarSealed = true;
            _altarTimer = 0f;
            if (_altarChargeSr != null) _altarChargeSr.enabled = false;

            // Or sur toutes les cartes : ce qui est dore est un but
            Color gold = MorganaGoalGold;
            const string themeKey = "goal";

            Sprite ringSp = MorganaFxArt.Get("orbe_or_cercle");
            const float ringBaseScale = MorganaAnchorCaptureRadius * 2f / (176f / MorganaFxArt.Ppu); // cercle dessine de 176 px

            Sprite progSp = PixelSpriteFactory.GetRingSprite(
                "morgana_anchor_prog_" + themeKey,
                48,
                new Color(gold.r, gold.g, gold.b, 0.30f),
                gold,
                3.2f);
            _morganaAnchorAngleSeed += 0.95f + UnityEngine.Random.Range(0.25f, 0.75f);
            Vector2 altar = WorldConfig.AltarPos;

            for (int i = 0; i < count; i++)
            {
                float baseAng = _morganaAnchorAngleSeed + (i * Mathf.PI * 2f / count);
                Vector2 spot = FindMorganaAnchorSpot(baseAng, i);
                int coreSortOrder = Mathf.RoundToInt(-spot.y * 100f) + 16;

                GameObject root = new GameObject("MorganaEclipseAnchor_" + i);
                root.transform.position = new Vector3(spot.x, spot.y, 0f);

                // Anneau runique gothique d'interaction
                GameObject ringGo = new GameObject("AnchorRing");
                ringGo.transform.SetParent(root.transform, false);
                ringGo.transform.localScale = Vector3.one * ringBaseScale;
                SpriteRenderer ringSr = ringGo.AddComponent<SpriteRenderer>();
                ringSr.sprite = ringSp;
                ringSr.sortingOrder = -9935;

                // Cercle dore de progression (remplissage a la capture)
                GameObject progGo = new GameObject("AnchorProgress");
                progGo.transform.SetParent(root.transform, false);
                progGo.transform.localScale = Vector3.one * 0.08f;
                SpriteRenderer progSr = progGo.AddComponent<SpriteRenderer>();
                progSr.sprite = progSp;
                progSr.enabled = false;
                progSr.sortingOrder = -9934;

                // Pilier vertical translucide (balise lisible sur toute l'arene)
                GameObject beamGo = new GameObject("AnchorBeaconBeam");
                beamGo.transform.SetParent(root.transform, false);
                SpriteRenderer beamSr = beamGo.AddComponent<SpriteRenderer>();
                beamSr.sprite = MorganaFxArt.Get("balise");
                beamSr.color = new Color(gold.r, gold.g, gold.b, 0.42f);
                beamSr.sortingOrder = coreSortOrder - 2;

                // Orbe d'Ancre anime : un soleil captif dans sa cage
                GameObject coreGo = new GameObject("AnchorCore");
                coreGo.transform.SetParent(root.transform, false);
                coreGo.transform.localPosition = new Vector3(0f, MorganaAnchorCoreY, 0f);
                SpriteRenderer coreSr = coreGo.AddComponent<SpriteRenderer>();
                coreSr.sprite = MorganaFxArt.Get("orbe_or");
                coreSr.sortingOrder = coreSortOrder;

                // Chevron dore rebondissant au-dessus de l'orbe (pointe vers le bas)
                GameObject arrowGo = new GameObject("AnchorPointerArrow");
                arrowGo.transform.SetParent(root.transform, false);
                arrowGo.transform.localPosition = new Vector3(0f, MorganaAnchorCoreY + 1.7f, 0f);
                SpriteRenderer arrowSr = arrowGo.AddComponent<SpriteRenderer>();
                arrowSr.sprite = MorganaFxArt.Get("fleche_or");
                arrowSr.sortingOrder = 5465;

                // Conteneur de lien energetique Ancre -> Autel (unscaled pour preserver les perles)
                Vector2 tetherStart = spot + Vector2.up * 0.50f;
                Vector2 tetherEnd = altar + Vector2.up * 0.20f;
                Vector2 delta = tetherEnd - tetherStart;
                float dist = Mathf.Max(0.5f, delta.magnitude);
                float deg = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
                Vector3 tetherMid = new Vector3((tetherStart.x + tetherEnd.x) * 0.5f, (tetherStart.y + tetherEnd.y) * 0.5f, 0f);
                Quaternion tetherRot = Quaternion.Euler(0f, 0f, deg);

                GameObject tetherContainer = new GameObject("MorganaAnchorTether_" + i);
                tetherContainer.transform.position = Vector3.zero;

                GameObject tetherOuterGo = new GameObject("TetherOuter");
                tetherOuterGo.transform.SetParent(tetherContainer.transform, false);
                tetherOuterGo.transform.position = tetherMid;
                tetherOuterGo.transform.rotation = tetherRot;
                SpriteRenderer tetherSr = tetherOuterGo.AddComponent<SpriteRenderer>();
                tetherSr.sprite = MorganaFxArt.Get("chaine");
                tetherSr.drawMode = SpriteDrawMode.Tiled;
                tetherSr.size = new Vector2(dist, 32f / MorganaFxArt.Ppu);
                tetherSr.color = WithAlpha(MorganaSignatureViolet, 0.8f);
                tetherSr.sortingOrder = -9940;

                _morganaAnchors.Add(new MorganaEclipseAnchor
                {
                    Go = root,
                    RingSr = ringSr,
                    RingBaseScale = ringBaseScale,
                    ProgressSr = progSr,
                    CoreSr = coreSr,
                    BeaconBeamSr = beamSr,
                    PointerArrowSr = arrowSr,
                    TetherGo = tetherContainer,
                    TetherSr = tetherSr,
                    TetherLength = dist,
                    Pos = spot,
                    CaptureTimer = 0f,
                    PulsePhase = i * 1.57f,
                    SpawnAge = 0f,
                    Active = true,
                    Index = i
                });

                SpawnBurst(spot + Vector2.up * 0.50f, 10, gold);
                SpawnParticle(spot, Vector2.zero, 0.58f, MorganaGoalGold, ParticleKind.PerfectDodgeRing, 1.35f);
            }

            _audio?.PlayAt("varehim_altar_seal", altar);
        }

        private Vector2 FindMorganaAnchorSpot(float baseAng, int index)
        {
            Vector2 altar = WorldConfig.AltarPos;
            float[] radii = { 8.8f, MorganaOrbMaxRadius, 8.0f, MorganaOrbMinRadius };

            for (int rIdx = 0; rIdx < radii.Length; rIdx++)
            {
                float rad = radii[rIdx];
                for (int offsetStep = 0; offsetStep < 13; offsetStep++)
                {
                    float ang = baseAng + (offsetStep == 0 ? 0f : ((offsetStep % 2 == 1 ? 1f : -1f) * ((offsetStep + 1) / 2) * 0.20f));
                    Vector2 cand = altar + new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad);
                    if (cand.x < WorldConfig.BorderPad + 2.0f || cand.x > WorldConfig.WorldW - WorldConfig.BorderPad - 2.0f) continue;
                    if (cand.y < WorldConfig.BorderPad + 2.0f || cand.y > WorldConfig.WorldH - WorldConfig.BorderPad - 2.0f) continue;
                    if (IsPointBlocked(cand.x, cand.y, 1.0f)) continue;
                    if (Vector2.Distance(cand, altar) < WorldConfig.AltarSanctuaryRadius + 1.2f) continue;

                    bool tooClose = false;
                    for (int j = 0; j < _morganaAnchors.Count; j++)
                    {
                        if (_morganaAnchors[j] != null && Vector2.Distance(cand, _morganaAnchors[j].Pos) < 6.0f)
                        {
                            tooClose = true;
                            break;
                        }
                    }
                    if (!tooClose) return cand;
                }
            }

            // Repli : premier point libre autour de l'Autel, sans contrainte d'espacement
            for (int k = 0; k < 24; k++)
            {
                float ang = baseAng + k * (Mathf.PI * 2f / 24f);
                Vector2 cand = altar + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 8.4f;
                if (!IsPointBlocked(cand.x, cand.y, 0.8f)) return cand;
            }
            return altar + new Vector2(Mathf.Cos(baseAng), Mathf.Sin(baseAng)) * MorganaOrbMaxRadius;
        }

        private void UpdateMorganaArenaAndAnchors(float worldDt, float realDt)
        {
            if (_morganaArenaWallFxCd > 0f)
                _morganaArenaWallFxCd = Mathf.Max(0f, _morganaArenaWallFxCd - realDt);

            GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);
            float t = _morganaAnimT;
            Vector2 altar = WorldConfig.AltarPos;

            bool introActive = IsMorganaIntroLocked();
            float introProgress = GetMorganaIntroProgress01();
            bool showAltarSeal = _morganaMode == MorganaMode.DuelIntro
                || _morganaMode == MorganaMode.PhaseTransition
                || _morganaAltarSealed;

            _morganaArenaScene?.Update(
                realDt,
                t,
                _morganaDuelPhase,
                introActive,
                introProgress,
                showAltarSeal,
                _playerPos,
                altar,
                MorganaArenaRadius,
                primary,
                secondary,
                accent,
                CrimsonVfxSettings.DecorativeFxEnabled);

            bool allowCapture = _morganaMode == MorganaMode.DuelActive;
            bool animateAnchors = allowCapture || _morganaMode == MorganaMode.DuelIntro;
            if (!animateAnchors)
                return;

            Color gold = GameCatalog.Hex("#fde047");

            // Mise a jour des Ancres d'Eclipse actives (visuel en DuelIntro + DuelActive, capture en DuelActive seul)
            for (int i = _morganaAnchors.Count - 1; i >= 0; i--)
            {
                MorganaEclipseAnchor a = _morganaAnchors[i];
                if (a == null || !a.Active || a.Go == null)
                    continue;

                a.SpawnAge += realDt;
                float dist = Vector2.Distance(_playerPos, a.Pos);

                if (allowCapture)
                {
                    bool playerInRange = !IsPlayerInTree() && dist <= MorganaAnchorCaptureRadius;

                    // 1) Bat Dash au travers -> destruction instantanee !
                    if (playerInRange && _dashTimer > 0f)
                    {
                        BreakMorganaAnchor(a, "dash");
                        continue;
                    }

                    // 3) Rester dans le cercle de l'Ancre un court instant
                    if (playerInRange)
                    {
                        a.CaptureTimer += realDt;
                        if (a.CaptureTimer >= MorganaAnchorStandDuration)
                        {
                            BreakMorganaAnchor(a, "stand");
                            continue;
                        }
                    }
                    else if (a.CaptureTimer > 0f)
                    {
                        a.CaptureTimer = Mathf.Max(0f, a.CaptureTimer - realDt * 1.4f);
                    }
                }

                // Animation visuelle complete de l'Ancre et de ses perles d'energie vers l'Autel
                float prog = Mathf.Clamp01(a.CaptureTimer / MorganaAnchorStandDuration);
                float spawnT = Mathf.Clamp01(a.SpawnAge / 0.42f);
                float popScale = spawnT < 1f
                    ? (EaseOutCubic(spawnT) * (1f + Mathf.Sin(spawnT * Mathf.PI) * 0.24f))
                    : 1f;
                float bob = Mathf.Sin(t * 4.8f + a.PulsePhase) * 0.16f;
                float nearBoost = Mathf.Clamp01(1f - Mathf.Max(0f, dist - MorganaAnchorCaptureRadius) / 4.5f);

                if (a.RingSr != null)
                {
                    a.RingSr.transform.Rotate(0f, 0f, realDt * (22f + prog * 65f));
                    a.RingSr.transform.localScale = Vector3.one * (a.RingBaseScale * popScale);
                    Color rc = Color.Lerp(gold, Color.white, Mathf.Max(prog, nearBoost * 0.35f));
                    a.RingSr.color = new Color(rc.r, rc.g, rc.b, (0.78f + 0.18f * Mathf.Sin(t * 5.8f + a.PulsePhase)) * spawnT);
                }

                if (a.ProgressSr != null)
                {
                    a.ProgressSr.enabled = allowCapture && prog > 0.02f;
                    a.ProgressSr.transform.localScale = Vector3.one * (MorganaAnchorCaptureRadius * Mathf.Lerp(0.12f, 1.0f, prog));
                    a.ProgressSr.color = new Color(gold.r, gold.g, gold.b, 0.50f + 0.48f * prog);
                }

                if (a.CoreSr != null)
                {
                    a.CoreSr.sprite = MorganaFxArt.Loop("orbe_or", t + a.Index * 0.2f, 9f);
                    a.CoreSr.transform.localPosition = new Vector3(0f, MorganaAnchorCoreY + bob, 0f);
                    a.CoreSr.transform.localScale = Vector3.one * ((1f + prog * 0.22f) * popScale);
                }

                if (a.BeaconBeamSr != null)
                {
                    float beamPulse = 0.5f + 0.5f * Mathf.Sin(t * 4.4f + a.PulsePhase);
                    a.BeaconBeamSr.sprite = MorganaFxArt.Loop("balise", t + a.Index * 0.15f, 9f);
                    a.BeaconBeamSr.transform.localScale = new Vector3((1f + prog * 0.32f) * popScale, popScale, 1f);
                    a.BeaconBeamSr.color = WithAlpha(gold, (0.55f + 0.18f * beamPulse + prog * 0.25f) * spawnT);
                }

                if (a.PointerArrowSr != null)
                {
                    float bounce = Mathf.Sin(t * 7.5f + a.PulsePhase) * 0.18f;
                    a.PointerArrowSr.sprite = MorganaFxArt.Loop("fleche_or", t, 9f);
                    a.PointerArrowSr.transform.localPosition = new Vector3(0f, MorganaAnchorCoreY + 1.7f + bounce, 0f);
                    a.PointerArrowSr.transform.localScale = Vector3.one * ((1f + 0.12f * nearBoost + 0.14f * prog) * popScale);
                    a.PointerArrowSr.color = new Color(1f, 1f, 1f, spawnT);
                }

                if (a.TetherSr != null)
                {
                    float wave = 0.5f + 0.5f * Mathf.Sin(t * 8.2f + a.PulsePhase);
                    a.TetherSr.sprite = MorganaFxArt.Loop("chaine", t, 12f);
                    a.TetherSr.transform.localScale = new Vector3(1f, Mathf.Max(0.05f, spawnT), 1f);
                    a.TetherSr.color = WithAlpha(MorganaSignatureViolet, (0.62f + 0.25f * wave) * spawnT);
                }
            }
        }

        private void BreakMorganaAnchor(MorganaEclipseAnchor anchor, string source)
        {
            if (anchor == null || !anchor.Active) return;
            anchor.Active = false;
            Vector2 pos = anchor.Pos;

            if (anchor.Go != null) Destroy(anchor.Go);
            if (anchor.TetherGo != null) Destroy(anchor.TetherGo);
            anchor.Go = null;
            anchor.TetherGo = null;

            Color gold = GameCatalog.Hex("#fde047");
            Color amethyst = GameCatalog.Hex("#c084fc");

            // La cage s'ouvre dans une gerbe d'or
            PlayMorganaFx("orbe_or_brisee", pos + Vector2.up * MorganaAnchorCoreY, 1.25f, 0.60f, 5470);
            SpawnBurst(pos + Vector2.up * MorganaAnchorCoreY, 10, gold);
            _audio?.PlayAt("mystery_chime", pos);
            TriggerShake(0.16f, 0.18f);

            // Le compte restant est affiche par le bandeau du but
            if (CountActiveMorganaAnchors() > 0)
            {
                SpawnFloatLabel(
                    pos + Vector2.up * 1.75f,
                    source == "counter"
                        ? CrimsonLoc.Pick6("CONTRE-ECLIPSE !", "COUNTER-ECLIPSE!", "CONTRA-ECLIPSE!", "KONTER-FINSTERNIS!", "CONTRO-ECLISSI!", "CONTRA-ECLIPSE!")
                        : CrimsonLoc.Pick6("ORBE BRISE !", "ORB SHATTERED!", "ORBE ROTO!", "ORB ZERBROCHEN!", "SFERA SPEZZATA!", "ORBE QUEBRADO!"),
                    gold);
            }
            else
            {
                _morganaAltarSealed = false;
                Vector2 altar = WorldConfig.AltarPos;
                _morganaArenaScene?.TriggerAltarCageShatter(altar);

                SpawnBurst(altar + Vector2.up * 0.5f, 20, gold);
                SpawnBurst(altar + Vector2.up * 0.5f, 12, amethyst);
                SpawnParticle(altar, Vector2.zero, 0.72f, gold, ParticleKind.PerfectDodgeRing, 2.35f);
                SpawnParticle(altar, Vector2.zero, 0.88f, amethyst, ParticleKind.PerfectDodgeRing, 3.05f);
                SpawnParticle(altar, Vector2.zero, 0.78f, gold, ParticleKind.AscensionBeam, 1.55f);
                _audio?.Play("boss_hit");
                TriggerShake(0.24f, 0.25f);
                SpawnFloatLabel(
                    altar + Vector2.up * 2.4f,
                    CrimsonLoc.Pick6("AUTEL LIBERE !", "ALTAR UNSEALED!", "ALTAR LIBERADO!", "ALTAR ENTSIEGELT!", "ALTARE LIBERATO!", "ALTAR LIBERADO!"),
                    gold);
            }
        }

        private void TryBreakMorganaAnchorsByDash(Vector2 pos)
        {
            if (_morganaMode != MorganaMode.DuelActive || !_morganaAltarSealed) return;
            for (int i = _morganaAnchors.Count - 1; i >= 0; i--)
            {
                MorganaEclipseAnchor a = _morganaAnchors[i];
                if (a != null && a.Active && Vector2.Distance(pos, a.Pos) <= MorganaAnchorCaptureRadius + 0.35f)
                {
                    BreakMorganaAnchor(a, "dash");
                }
            }
        }

        private void OnMorganaCharmPulseTriggered(Vector2 origin)
        {
            if (_morganaMode != MorganaMode.DuelActive || !_morganaAltarSealed) return;
            for (int i = _morganaAnchors.Count - 1; i >= 0; i--)
            {
                MorganaEclipseAnchor a = _morganaAnchors[i];
                if (a != null && a.Active && Vector2.Distance(origin, a.Pos) <= MorganaAnchorCharmMaxRange)
                {
                    SpawnMorganaBloodStrikeBeam(origin + Vector2.up * 0.45f, a.Pos + Vector2.up * 0.45f, GameCatalog.Hex("#fde047"), GameCatalog.Hex("#ec4899"), 0.40f);
                    BreakMorganaAnchor(a, "pulse");
                }
            }
        }

        private bool TryBreakOneMorganaAnchorByCounterEclipse(Vector2 fromPos)
        {
            if (_morganaMode != MorganaMode.DuelActive || !_morganaAltarSealed) return false;

            MorganaEclipseAnchor closest = null;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < _morganaAnchors.Count; i++)
            {
                MorganaEclipseAnchor a = _morganaAnchors[i];
                if (a == null || !a.Active) continue;
                float dSq = (a.Pos - fromPos).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    closest = a;
                }
            }

            if (closest == null) return false;

            SpawnMorganaBloodStrikeBeam(fromPos + Vector2.up * 0.55f, closest.Pos + Vector2.up * 0.50f, GameCatalog.Hex("#fef08a"), GameCatalog.Hex("#f59e0b"), 0.52f);
            BreakMorganaAnchor(closest, "counter");
            return true;
        }

        private void ClampPlayerInsideMorganaArena()
        {
            if (!IsMorganaDuelActive()) return;
            Vector2 altar = WorldConfig.AltarPos;
            Vector2 rel = _playerPos - altar;
            float maxR = MorganaArenaRadius - 0.65f;
            float distSq = rel.sqrMagnitude;
            if (distSq <= maxR * maxR) return;

            float dist = Mathf.Sqrt(distSq);
            Vector2 dir = dist > 0.001f ? (rel / dist) : Vector2.down;
            Vector2 clamped = altar + dir * maxR;
            if (!IsPointBlocked(clamped.x, clamped.y, 0.45f))
            {
                _playerPos = clamped;
            }
            else
            {
                Vector2 pullIn = altar + dir * (maxR - 1.2f);
                if (!IsPointBlocked(pullIn.x, pullIn.y, 0.45f))
                    _playerPos = pullIn;
            }

            if (_morganaArenaWallFxCd <= 0f)
            {
                _morganaArenaWallFxCd = 0.45f;
                GetMorganaThemeColors(out Color primary, out _, out _);
                SpawnBurst(_playerPos + Vector2.up * 0.4f, 4, primary);
            }
        }

        private bool TryFindMorganaArenaGirlSpawnPos(out Vector2 pos)
        {
            pos = Vector2.zero;
            if (!IsMorganaDuelActive()) return false;

            Vector2 altar = WorldConfig.AltarPos;
            for (int tries = 0; tries < 28; tries++)
            {
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float rad = Mathf.Sqrt(UnityEngine.Random.value) * (MorganaArenaRadius - 2.2f);
                if (rad < 4.2f) rad = UnityEngine.Random.Range(5.0f, MorganaArenaRadius - 2.4f);
                Vector2 cand = altar + new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad);
                if (cand.x < WorldConfig.BorderPad + 1.5f || cand.x > WorldConfig.WorldW - WorldConfig.BorderPad - 1.5f) continue;
                if (cand.y < WorldConfig.BorderPad + 1.5f || cand.y > WorldConfig.WorldH - WorldConfig.BorderPad - 1.5f) continue;
                if (IsPointBlocked(cand.x, cand.y, 0.85f)) continue;
                if (Vector2.Distance(cand, _playerPos) < 4.8f) continue;
                pos = cand;
                return true;
            }
            return false;
        }
    }
}

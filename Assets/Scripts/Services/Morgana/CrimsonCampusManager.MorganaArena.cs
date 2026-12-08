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
        //   3) Rester dans son cercle 0.55s
        // =====================================================================
        private const float MorganaArenaRadius = 21.5f;
        private const float MorganaAnchorCaptureRadius = 2.35f;
        private const float MorganaAnchorStandDuration = 0.55f;
        private const float MorganaAnchorCharmMaxRange = 7.5f;

        private sealed class MorganaEclipseAnchor
        {
            public GameObject Go;
            public SpriteRenderer RingSr;
            public SpriteRenderer ProgressSr;
            public SpriteRenderer CoreSr;
            public GameObject TetherGo;
            public SpriteRenderer TetherSr;
            public Vector2 Pos;
            public float CaptureTimer;
            public float PulsePhase;
            public bool Active;
            public int Index;
        }

        private readonly List<MorganaEclipseAnchor> _morganaAnchors = new List<MorganaEclipseAnchor>();
        private GameObject _morganaArenaRingGo;
        private SpriteRenderer _morganaArenaRingSr;
        private GameObject _morganaArenaOuterGlowGo;
        private SpriteRenderer _morganaArenaOuterGlowSr;
        private GameObject _morganaAltarSealGo;
        private SpriteRenderer _morganaAltarSealSr;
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

            // Bordure runique lumineuse de l'Arene Lunaire (rayon 21.5u)
            _morganaArenaRingGo = new GameObject("MorganaLunarArenaRing");
            _morganaArenaRingGo.transform.position = new Vector3(center.x, center.y, 0f);
            _morganaArenaRingGo.transform.localScale = Vector3.one * (MorganaArenaRadius / 0.96f);
            _morganaArenaRingSr = _morganaArenaRingGo.AddComponent<SpriteRenderer>();
            _morganaArenaRingSr.sprite = PixelSpriteFactory.GetRingSprite(
                "morgana_arena_rim_" + themeKey,
                128,
                new Color(primary.r, primary.g, primary.b, 0.03f),
                primary,
                3.2f);
            _morganaArenaRingSr.sortingOrder = -9962;

            // Anneau exterieur subtil pour souligner le perimetre de combat
            _morganaArenaOuterGlowGo = new GameObject("MorganaLunarArenaOuter");
            _morganaArenaOuterGlowGo.transform.position = new Vector3(center.x, center.y, 0f);
            _morganaArenaOuterGlowGo.transform.localScale = Vector3.one * ((MorganaArenaRadius + 0.55f) / 0.96f);
            _morganaArenaOuterGlowSr = _morganaArenaOuterGlowGo.AddComponent<SpriteRenderer>();
            _morganaArenaOuterGlowSr.sprite = PixelSpriteFactory.GetRingSprite(
                "morgana_arena_outer_" + themeKey,
                128,
                Color.clear,
                secondary,
                2.0f);
            _morganaArenaOuterGlowSr.sortingOrder = -9963;

            // Sceau d'Eclipse sur l'Autel tant que les Ancres sont actives
            _morganaAltarSealGo = new GameObject("MorganaAltarEclipseSeal");
            _morganaAltarSealGo.transform.position = new Vector3(center.x, center.y, 0f);
            _morganaAltarSealGo.transform.localScale = Vector3.one * (WorldConfig.AltarSanctuaryRadius * 1.04f);
            _morganaAltarSealSr = _morganaAltarSealGo.AddComponent<SpriteRenderer>();
            _morganaAltarSealSr.sprite = PixelSpriteFactory.GetRingSprite(
                "morgana_altar_seal_" + themeKey,
                64,
                new Color(primary.r * 0.45f, primary.g * 0.25f, primary.b * 0.55f, 0.34f),
                accent,
                3.8f);
            _morganaAltarSealSr.sortingOrder = -9942;

            _morganaAltarSealed = true;
            _morganaArenaWallFxCd = 0f;
            _morganaAnchorAngleSeed = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        }

        private void DestroyMorganaArenaVisuals()
        {
            ClearMorganaEclipseAnchors();
            if (_morganaArenaRingGo != null) Destroy(_morganaArenaRingGo);
            if (_morganaArenaOuterGlowGo != null) Destroy(_morganaArenaOuterGlowGo);
            if (_morganaAltarSealGo != null) Destroy(_morganaAltarSealGo);
            _morganaArenaRingGo = null;
            _morganaArenaRingSr = null;
            _morganaArenaOuterGlowGo = null;
            _morganaArenaOuterGlowSr = null;
            _morganaAltarSealGo = null;
            _morganaAltarSealSr = null;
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

            GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);
            string themeKey = _morganaThemeScenario.ToString();
            Sprite ringSp = PixelSpriteFactory.GetRingSprite(
                "morgana_anchor_ring_" + themeKey,
                48,
                new Color(primary.r, primary.g, primary.b, 0.16f),
                primary,
                3.2f);
            Sprite progSp = PixelSpriteFactory.GetRingSprite(
                "morgana_anchor_prog_" + themeKey,
                48,
                new Color(accent.r, accent.g, accent.b, 0.28f),
                accent,
                2.6f);
            Sprite coreSp = PixelSpriteFactory.GetRingSprite(
                "morgana_anchor_core_" + themeKey,
                24,
                secondary,
                accent,
                2.8f);
            Sprite tetherSp = PixelSpriteFactory.GetSolidRectSprite(
                "morgana_anchor_tether_" + themeKey,
                8,
                8,
                Color.white,
                8f);

            _morganaAnchorAngleSeed += 0.95f + UnityEngine.Random.Range(0.25f, 0.75f);
            Vector2 altar = WorldConfig.AltarPos;

            for (int i = 0; i < count; i++)
            {
                float baseAng = _morganaAnchorAngleSeed + (i * Mathf.PI * 2f / count);
                Vector2 spot = FindMorganaAnchorSpot(baseAng, i);

                GameObject root = new GameObject("MorganaEclipseAnchor_" + i);
                root.transform.position = new Vector3(spot.x, spot.y, 0f);

                // Anneau de zone d'interaction
                GameObject ringGo = new GameObject("AnchorRing");
                ringGo.transform.SetParent(root.transform, false);
                ringGo.transform.localScale = Vector3.one * MorganaAnchorCaptureRadius;
                SpriteRenderer ringSr = ringGo.AddComponent<SpriteRenderer>();
                ringSr.sprite = ringSp;
                ringSr.sortingOrder = -9935;

                // Cercle de progression (remplissage 0.55s)
                GameObject progGo = new GameObject("AnchorProgress");
                progGo.transform.SetParent(root.transform, false);
                progGo.transform.localScale = Vector3.one * 0.08f;
                SpriteRenderer progSr = progGo.AddComponent<SpriteRenderer>();
                progSr.sprite = progSp;
                progSr.sortingOrder = -9934;

                // Pylone / cristal central lumineux
                GameObject coreGo = new GameObject("AnchorCore");
                coreGo.transform.SetParent(root.transform, false);
                coreGo.transform.localPosition = new Vector3(0f, 0.48f, 0f);
                coreGo.transform.localScale = Vector3.one * 0.82f;
                SpriteRenderer coreSr = coreGo.AddComponent<SpriteRenderer>();
                coreSr.sprite = coreSp;
                coreSr.sortingOrder = Mathf.RoundToInt(-spot.y * 100f) + 14;

                // Faisceau d'energie reliant l'Ancre directement a l'Autel
                Vector2 delta = altar - spot;
                float dist = Mathf.Max(0.5f, delta.magnitude);
                float deg = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
                GameObject tetherGo = new GameObject("MorganaAnchorTether_" + i);
                tetherGo.transform.position = new Vector3((spot.x + altar.x) * 0.5f, (spot.y + altar.y) * 0.5f + 0.15f, 0f);
                tetherGo.transform.rotation = Quaternion.Euler(0f, 0f, deg);
                tetherGo.transform.localScale = new Vector3(dist, 0.20f, 1f);
                SpriteRenderer tetherSr = tetherGo.AddComponent<SpriteRenderer>();
                tetherSr.sprite = tetherSp;
                tetherSr.color = new Color(primary.r, primary.g, primary.b, 0.55f);
                tetherSr.sortingOrder = -9940;

                _morganaAnchors.Add(new MorganaEclipseAnchor
                {
                    Go = root,
                    RingSr = ringSr,
                    ProgressSr = progSr,
                    CoreSr = coreSr,
                    TetherGo = tetherGo,
                    TetherSr = tetherSr,
                    Pos = spot,
                    CaptureTimer = 0f,
                    PulsePhase = i * 1.57f,
                    Active = true,
                    Index = i
                });

                SpawnBurst(spot + Vector2.up * 0.45f, 8, primary);
                SpawnParticle(spot, Vector2.zero, 0.55f, primary, ParticleKind.PerfectDodgeRing, 1.15f);
            }

            _audio?.PlayAt("varehim_altar_seal", altar);
            SpawnFloatLabel(
                altar + Vector2.up * 2.5f,
                CrimsonLoc.Pick(
                    $"AUTEL SCELLE : BRISE {count} ANCRES !",
                    $"ALTAR SEALED: SHATTER {count} ANCHORS!",
                    $"ALTAR SELLADO: ROMPE {count} ANCLAS!"),
                accent);
        }

        private Vector2 FindMorganaAnchorSpot(float baseAng, int index)
        {
            Vector2 altar = WorldConfig.AltarPos;
            float[] radii = { 12.8f, 10.6f, 14.8f, 9.2f, 16.4f };

            for (int rIdx = 0; rIdx < radii.Length; rIdx++)
            {
                float rad = radii[rIdx];
                for (int offsetStep = 0; offsetStep < 8; offsetStep++)
                {
                    float ang = baseAng + (offsetStep == 0 ? 0f : ((offsetStep % 2 == 1 ? 1f : -1f) * ((offsetStep + 1) / 2) * 0.24f));
                    Vector2 cand = altar + new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad);
                    if (cand.x < WorldConfig.BorderPad + 2.0f || cand.x > WorldConfig.WorldW - WorldConfig.BorderPad - 2.0f) continue;
                    if (cand.y < WorldConfig.BorderPad + 2.0f || cand.y > WorldConfig.WorldH - WorldConfig.BorderPad - 2.0f) continue;
                    if (IsPointBlocked(cand.x, cand.y, 1.0f)) continue;
                    if (Vector2.Distance(cand, altar) < WorldConfig.AltarSanctuaryRadius + 3.2f) continue;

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

            // Repli garanti sur un rayon libre proche de l'Autel
            float fbAng = baseAng + index * 0.45f;
            return altar + new Vector2(Mathf.Cos(fbAng) * 9.5f, Mathf.Sin(fbAng) * 9.5f);
        }

        private void UpdateMorganaArenaAndAnchors(float worldDt, float realDt)
        {
            if (_morganaArenaWallFxCd > 0f)
                _morganaArenaWallFxCd = Mathf.Max(0f, _morganaArenaWallFxCd - realDt);

            GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);
            float t = _morganaAnimT;

            if (_morganaArenaRingGo != null && _morganaArenaRingSr != null)
            {
                _morganaArenaRingGo.transform.Rotate(0f, 0f, realDt * (_morganaDuelPhase >= 3 ? 11f : 6f));
                float a = 0.58f + 0.22f * Mathf.Sin(t * 3.4f);
                Color c = _morganaDuelPhase >= 3 ? Color.Lerp(primary, secondary, 0.55f) : primary;
                _morganaArenaRingSr.color = new Color(c.r, c.g, c.b, a);
            }

            if (_morganaArenaOuterGlowGo != null && _morganaArenaOuterGlowSr != null)
            {
                _morganaArenaOuterGlowGo.transform.Rotate(0f, 0f, -realDt * 4.5f);
                float a = 0.34f + 0.16f * Mathf.Sin(t * 2.6f + 1.2f);
                _morganaArenaOuterGlowSr.color = new Color(secondary.r, secondary.g, secondary.b, a);
            }

            bool showAltarSeal = _morganaMode == MorganaMode.DuelIntro
                || _morganaMode == MorganaMode.PhaseTransition
                || _morganaAltarSealed;
            if (_morganaAltarSealGo != null && _morganaAltarSealSr != null)
            {
                _morganaAltarSealGo.SetActive(showAltarSeal);
                if (showAltarSeal)
                {
                    _morganaAltarSealGo.transform.Rotate(0f, 0f, -realDt * 28f);
                    float pulse = 0.72f + 0.24f * Mathf.Sin(t * 6.5f);
                    _morganaAltarSealSr.color = new Color(primary.r, primary.g, primary.b, pulse);
                }
            }

            if (_morganaMode != MorganaMode.DuelActive)
                return;

            // Mise a jour des Ancres d'Eclipse actives
            for (int i = _morganaAnchors.Count - 1; i >= 0; i--)
            {
                MorganaEclipseAnchor a = _morganaAnchors[i];
                if (a == null || !a.Active || a.Go == null)
                    continue;

                float dist = Vector2.Distance(_playerPos, a.Pos);
                bool playerInRange = !IsPlayerInTree() && dist <= MorganaAnchorCaptureRadius;

                // 1) Bat Dash au travers -> destruction instantanee !
                if (playerInRange && _dashTimer > 0f)
                {
                    BreakMorganaAnchor(a, "dash");
                    continue;
                }

                // 3) Rester dans le cercle de l'Ancre pendant 0.55s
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

                // Animation visuelle de l'Ancre et de son faisceau vers l'Autel
                float prog = Mathf.Clamp01(a.CaptureTimer / MorganaAnchorStandDuration);
                float bob = Mathf.Sin(t * 4.8f + a.PulsePhase) * 0.16f;
                if (a.RingSr != null)
                {
                    a.RingSr.transform.Rotate(0f, 0f, realDt * 42f);
                    Color rc = Color.Lerp(primary, accent, prog);
                    a.RingSr.color = new Color(rc.r, rc.g, rc.b, 0.76f + 0.20f * Mathf.Sin(t * 6f + a.PulsePhase));
                }
                if (a.ProgressSr != null)
                {
                    a.ProgressSr.enabled = prog > 0.02f;
                    a.ProgressSr.transform.localScale = Vector3.one * (MorganaAnchorCaptureRadius * Mathf.Lerp(0.12f, 1.0f, prog));
                    a.ProgressSr.color = new Color(accent.r, accent.g, accent.b, 0.45f + 0.45f * prog);
                }
                if (a.CoreSr != null)
                {
                    a.CoreSr.transform.localPosition = new Vector3(0f, 0.48f + bob, 0f);
                    float cs = 0.80f + 0.14f * Mathf.Sin(t * 7.2f + a.PulsePhase) + prog * 0.25f;
                    a.CoreSr.transform.localScale = Vector3.one * cs;
                    a.CoreSr.color = Color.Lerp(Color.white, accent, prog);
                }
                if (a.TetherSr != null)
                {
                    float beamAlpha = 0.42f + 0.26f * Mathf.Sin(t * 8.5f + a.PulsePhase);
                    Color tc = Color.Lerp(primary, secondary, 0.35f + 0.35f * Mathf.Sin(t * 5f + a.PulsePhase));
                    a.TetherSr.color = new Color(tc.r, tc.g, tc.b, beamAlpha);
                    float beamW = 0.16f + 0.07f * Mathf.Sin(t * 9f + a.PulsePhase);
                    Vector3 ls = a.TetherGo.transform.localScale;
                    a.TetherGo.transform.localScale = new Vector3(ls.x, beamW, 1f);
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
            SpawnBurst(pos + Vector2.up * 0.5f, 16, gold);
            SpawnParticle(pos, Vector2.zero, 0.58f, gold, ParticleKind.PerfectDodgeRing, 1.55f);
            _audio?.PlayAt("mystery_chime", pos);
            TriggerShake(0.16f, 0.18f);

            int remaining = CountActiveMorganaAnchors();
            if (remaining > 0)
            {
                string lbl = source == "counter"
                    ? CrimsonLoc.Pick($"CONTRE-ECLIPSE ! ANCRE BRISEE ({remaining} REST.)", $"COUNTER-ECLIPSE! ANCHOR SHATTERED ({remaining} LEFT)", $"CONTRA-ECLIPSE! ANCLA ROTA ({remaining} REST.)")
                    : CrimsonLoc.Pick($"ANCRE BRISEE ! ({remaining} REST.)", $"ANCHOR SHATTERED! ({remaining} LEFT)", $"ANCLA ROTA! ({remaining} REST.)");
                SpawnFloatLabel(pos + Vector2.up * 1.75f, lbl, gold);
            }
            else
            {
                _morganaAltarSealed = false;
                Vector2 altar = WorldConfig.AltarPos;
                SpawnBurst(altar + Vector2.up * 0.5f, 22, gold);
                SpawnParticle(altar, Vector2.zero, 0.72f, gold, ParticleKind.PerfectDodgeRing, 2.35f);
                _audio?.Play("boss_hit");
                TriggerShake(0.24f, 0.25f);
                SpawnFloatLabel(
                    altar + Vector2.up * 2.4f,
                    CrimsonLoc.Pick("AUTEL LIBERE ! FRAPPE MORGANA !", "ALTAR UNSEALED! STRIKE MORGANA!", "ALTAR LIBERADO! GOLPEA A MORGANA!"),
                    gold);
                int minNeed = GetMorganaMinRitualFollowers();
                ShowToast(CrimsonLoc.Pick(
                    $"Autel libere ! Amene {minNeed}+ fideles a l'Autel pour briser le bouclier de Morgana !",
                    $"Altar unsealed! Bring {minNeed}+ followers to the Altar to shatter Morgana's shield!",
                    $"Altar liberado! Lleva {minNeed}+ fieles al Altar para romper el escudo de Morgana!"));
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

using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // PORTAIL DEMONIAQUE DE VAREHIM (DECHIRURE DIMENSIONNELLE A L'ARRIVEE)
        // =====================================================================
        private const float VarehimPortalTearEndSec = 0.25f;
        private const float VarehimPortalEmergeEndSec = 0.75f;
        private const float VarehimPortalInstabilityEndSec = 1.36f;
        private const float VarehimPortalTotalDurationSec = 1.88f;
        private const float VarehimBaseScale = 1.15f;

        private struct VarehimPortalEmber
        {
            public SpriteRenderer Sr;
            public Vector2 LocalPos;
            public Vector2 Vel;
            public float Life;
            public float MaxLife;
            public float BaseScale;
            public int Variant;
            public bool BurstOut;
        }

        private sealed class VarehimDemonicPortal
        {
            public GameObject RootGo;
            public SpriteRenderer GroundPoolSr;
            public SpriteRenderer GlowSr;
            public SpriteRenderer BodySr;
            public SpriteRenderer RuneSr;
            public SpriteRenderer SlashSr;
            public SpriteRenderer ShockwaveSr;
            public SpriteRenderer BoltLeftSr;
            public SpriteRenderer BoltRightSr;
            public VarehimPortalEmber[] Embers;
            public Vector2 Pos;
            public Vector2 FaceDir;
            public EnemyEntity LinkedVarehim;
            public float Elapsed;
            public bool FinalBurstTriggered;
        }

        private readonly List<VarehimDemonicPortal> _varehimPortals = new List<VarehimDemonicPortal>();

        private void CleanupVarehimPortals()
        {
            for (int i = 0; i < _varehimPortals.Count; i++)
            {
                if (_varehimPortals[i] != null && _varehimPortals[i].RootGo != null)
                    Destroy(_varehimPortals[i].RootGo);
            }
            _varehimPortals.Clear();
        }

        private Vector2 ComputeVarehimPortalPosition(Vector2 varehimSpawnPos, Vector2 faceDir)
        {
            Vector2 dir = faceDir.sqrMagnitude > 0.001f ? faceDir.normalized : Vector2.right;
            return varehimSpawnPos - dir * 0.62f + new Vector2(0f, 0.14f);
        }

        private void SpawnVarehimDemonicPortal(Vector2 varehimSpawnPos, Vector2 faceDir, EnemyEntity linkedVarehim)
        {
            Vector2 dir = faceDir.sqrMagnitude > 0.001f ? faceDir.normalized : Vector2.right;
            Vector2 portalPos = ComputeVarehimPortalPosition(varehimSpawnPos, dir);

            if (linkedVarehim != null)
            {
                linkedVarehim.VarehimPortalPos = portalPos;
                linkedVarehim.HasVarehimPortal = true;
            }

            GameObject root = new GameObject("VarehimDemonicPortal");
            root.transform.position = new Vector3(portalPos.x, portalPos.y, 0f);

            int initOrder = ComputePortalSortingOrder(portalPos, linkedVarehim);

            // 1. Scorched abyssal fissure & crimson-violet ground halo
            GameObject groundGo = new GameObject("PortalGroundPool");
            groundGo.transform.SetParent(root.transform, false);
            groundGo.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            groundGo.transform.localScale = Vector3.one * 0.20f;
            SpriteRenderer groundSr = groundGo.AddComponent<SpriteRenderer>();
            groundSr.sprite = VfxSpriteAtlas.GetDemonicPortalGroundPoolSprite(0);
            groundSr.sortingOrder = -9962;
            groundSr.color = new Color(1f, 1f, 1f, 0f);

            // 2. Outer dimensional crimson-magenta soft glow behind the rift
            const float portalCenterY = 1.38f;
            GameObject glowGo = new GameObject("PortalGlow");
            glowGo.transform.SetParent(root.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, portalCenterY, 0f);
            glowGo.transform.localScale = new Vector3(1.6f, 2.2f, 1f);
            SpriteRenderer glowSr = glowGo.AddComponent<SpriteRenderer>();
            glowSr.sprite = VfxSpriteAtlas.GetSoftGlowSprite("varehim_portal_glow", GameCatalog.Hex("#c026d3"), 64);
            glowSr.sortingOrder = initOrder - 3;
            glowSr.color = new Color(1f, 0.55f, 0.88f, 0.25f);

            // 3. Expanding dimensional breach shockwave ring
            GameObject shockGo = new GameObject("PortalShockwave");
            shockGo.transform.SetParent(root.transform, false);
            shockGo.transform.localPosition = new Vector3(0f, portalCenterY, 0f);
            shockGo.transform.localScale = Vector3.one * 0.35f;
            SpriteRenderer shockSr = shockGo.AddComponent<SpriteRenderer>();
            shockSr.sprite = VfxSpriteAtlas.GetShockwaveRingSprite("varehim_portal_shock", GameCatalog.Hex("#ef1d42"), 96);
            shockSr.sortingOrder = initOrder - 2;
            shockSr.enabled = false;

            // 4. Main jagged vertical demonic rift body (centered pivot so it opens & closes in place)
            GameObject bodyGo = new GameObject("PortalVoidBody");
            bodyGo.transform.SetParent(root.transform, false);
            bodyGo.transform.localPosition = new Vector3(0f, portalCenterY, 0f);
            bodyGo.transform.localScale = new Vector3(0.05f, 0.55f, 1f);
            SpriteRenderer bodySr = bodyGo.AddComponent<SpriteRenderer>();
            bodySr.sprite = VfxSpriteAtlas.GetDemonicPortalBodySprite(0);
            bodySr.flipX = dir.x < -0.05f;
            bodySr.sortingOrder = initOrder - 1;
            bodySr.color = new Color(1f, 1f, 1f, 0f);

            // 5. Animated violet-magenta arcane rune & flame halo orbiting the tear
            GameObject runeGo = new GameObject("PortalRuneRing");
            runeGo.transform.SetParent(root.transform, false);
            runeGo.transform.localPosition = new Vector3(0f, portalCenterY, 0f);
            runeGo.transform.localScale = new Vector3(0.25f, 0.65f, 1f);
            SpriteRenderer runeSr = runeGo.AddComponent<SpriteRenderer>();
            runeSr.sprite = VfxSpriteAtlas.GetDemonicPortalRuneRingSprite(0);
            runeSr.flipX = dir.x < -0.05f;
            runeSr.sortingOrder = initOrder;
            runeSr.color = new Color(1f, 1f, 1f, 0f);

            // 6. Incandescent vertical spatial slash (opening tear & closing pinch flash)
            GameObject slashGo = new GameObject("PortalRiftSlash");
            slashGo.transform.SetParent(root.transform, false);
            slashGo.transform.localPosition = new Vector3(0f, portalCenterY, 0f);
            slashGo.transform.localScale = new Vector3(0.28f, 0.18f, 1f);
            SpriteRenderer slashSr = slashGo.AddComponent<SpriteRenderer>();
            slashSr.sprite = VfxSpriteAtlas.GetDemonicRiftSlashSprite(0);
            slashSr.sortingOrder = initOrder + 1;
            slashSr.color = Color.white;

            // 7. Twin jagged spatial lightning bolts cracking off the flanks
            SpriteRenderer boltLeftSr = CreatePortalBoltRenderer(root.transform, "PortalBoltLeft", new Vector3(-0.56f, 0.34f, 0f), 10f, initOrder + 1, 0);
            SpriteRenderer boltRightSr = CreatePortalBoltRenderer(root.transform, "PortalBoltRight", new Vector3(0.56f, 0.38f, 0f), -10f, initOrder + 1, 1);

            // 8. Self-contained crimson embers, magenta shards, and dark-violet wisps
            int emberCount = CrimsonVfxSettings.ScaleCount(16, 6);
            VarehimPortalEmber[] embers = new VarehimPortalEmber[emberCount];
            for (int i = 0; i < emberCount; i++)
            {
                GameObject eGo = new GameObject($"PortalEmber_{i}");
                eGo.transform.SetParent(root.transform, false);
                SpriteRenderer eSr = eGo.AddComponent<SpriteRenderer>();
                int variant = i % 3;
                eSr.sprite = VfxSpriteAtlas.GetDemonicPortalEmberSprite(variant);
                eSr.sortingOrder = initOrder + 12;

                VarehimPortalEmber emb = new VarehimPortalEmber
                {
                    Sr = eSr,
                    Variant = variant,
                    BaseScale = UnityEngine.Random.Range(0.60f, 0.98f),
                    BurstOut = true
                };
                ResetPortalEmber(ref emb, dir, true);
                eGo.transform.localPosition = new Vector3(emb.LocalPos.x, emb.LocalPos.y, 0f);
                embers[i] = emb;
            }

            VarehimDemonicPortal portal = new VarehimDemonicPortal
            {
                RootGo = root,
                GroundPoolSr = groundSr,
                GlowSr = glowSr,
                BodySr = bodySr,
                RuneSr = runeSr,
                SlashSr = slashSr,
                ShockwaveSr = shockSr,
                BoltLeftSr = boltLeftSr,
                BoltRightSr = boltRightSr,
                Embers = embers,
                Pos = portalPos,
                FaceDir = dir,
                LinkedVarehim = linkedVarehim,
                Elapsed = 0f,
                FinalBurstTriggered = false
            };

            _varehimPortals.Add(portal);

            // Initial visual alignment for Varehim at frame 0 so he never pops in front of a closed slit
            if (linkedVarehim != null)
                ApplyVarehimEmergenceVisual(linkedVarehim);
        }

        private static SpriteRenderer CreatePortalBoltRenderer(
            Transform parent, string name, Vector3 localPos, float rotZ, int sortOrder, int variant)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, rotZ);
            go.transform.localScale = Vector3.one * 0.95f;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = VfxSpriteAtlas.GetDemonicPortalLightningSprite(variant);
            sr.sortingOrder = sortOrder;
            sr.enabled = false;
            return sr;
        }

        private static void ResetPortalEmber(ref VarehimPortalEmber emb, Vector2 faceDir, bool initialBurst)
        {
            float ySpawn = UnityEngine.Random.Range(0.28f, 2.55f);
            float xSpread = initialBurst ? 0.22f : 0.72f;
            emb.LocalPos = new Vector2(UnityEngine.Random.Range(-xSpread, xSpread), ySpawn);

            float outAng = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float outSpd = initialBurst ? UnityEngine.Random.Range(2.4f, 4.8f) : UnityEngine.Random.Range(0.8f, 2.2f);
            Vector2 radial = new Vector2(Mathf.Cos(outAng) * outSpd, Mathf.Sin(outAng) * outSpd * 0.65f);
            Vector2 wake = faceDir * (initialBurst ? UnityEngine.Random.Range(0.8f, 2.2f) : UnityEngine.Random.Range(0.3f, 1.3f));
            emb.Vel = radial + wake + new Vector2(0f, UnityEngine.Random.Range(0.55f, 1.55f));
            emb.MaxLife = initialBurst ? UnityEngine.Random.Range(0.34f, 0.62f) : UnityEngine.Random.Range(0.45f, 0.85f);
            emb.Life = emb.MaxLife;
            emb.BurstOut = initialBurst;
        }

        private static int ComputePortalSortingOrder(Vector2 portalPos, EnemyEntity linkedVarehim)
        {
            int order = Mathf.RoundToInt(-portalPos.y * 100f) - 14;
            if (linkedVarehim != null && linkedVarehim.Sr != null)
                order = Mathf.Min(order, linkedVarehim.Sr.sortingOrder - 8);
            return Mathf.Max(-9945, order);
        }

        /// <summary>
        /// Harmonizes Varehim's emergence visual (fade-in, vertical-rift squeeze-to-lunge scale,
        /// portal-to-world surge offset, and shadow-crimson flash) with VarehimSpawnRampSec (0.75s)
        /// without altering his gameplay position or contact hitbox.
        /// </summary>
        private void ApplyVarehimEmergenceVisual(EnemyEntity e)
        {
            if (e == null || e.Kind != EnemyKind.Varehim || e.Go == null || e.Sr == null)
                return;

            float t = e.AliveTime;
            if (!e.HasVarehimPortal || t >= VarehimSpawnRampSec)
            {
                e.Go.transform.localScale = Vector3.one * VarehimBaseScale;
                if (e.AlertRingSr != null)
                {
                    Color rc = e.AlertRingSr.color;
                    rc.a = 1f;
                    e.AlertRingSr.color = rc;
                }
                return;
            }

            // 0.00s -> 0.14s : dark shadow glimpsed inside the vertical spatial tear
            // 0.14s -> 0.54s : bursts forcefully out of the gaping demonic portal into full scale
            // 0.54s -> 0.75s : settles from predatory lunge overshoot into full-speed chase
            float alpha = Mathf.Clamp01((t - 0.08f) / 0.28f);
            float emergeT = Mathf.Clamp01((t - 0.12f) / 0.42f);
            float easeOut = 1f - (1f - emergeT) * (1f - emergeT) * (1f - emergeT);

            float sx;
            float sy;
            if (t < 0.14f)
            {
                float pre = Mathf.Clamp01(t / 0.14f);
                sx = Mathf.Lerp(0.32f, 0.48f, pre);
                sy = Mathf.Lerp(0.68f, 0.84f, pre);
            }
            else if (t < 0.54f)
            {
                float punch = Mathf.Sin(emergeT * Mathf.PI) * 0.10f;
                sx = Mathf.Lerp(0.48f, 1.0f, easeOut) + punch;
                sy = Mathf.Lerp(0.84f, 1.0f, easeOut) + punch * 0.65f;
            }
            else
            {
                float settle = Mathf.Clamp01((t - 0.54f) / (VarehimSpawnRampSec - 0.54f));
                sx = Mathf.Lerp(1.04f, 1.0f, settle);
                sy = Mathf.Lerp(1.02f, 1.0f, settle);
            }

            e.Go.transform.localScale = new Vector3(VarehimBaseScale * sx, VarehimBaseScale * sy, 1f);

            // Visual surge out of the portal mouth toward logical e.Pos (hitbox untouched)
            Vector2 visualPos = Vector2.Lerp(e.VarehimPortalPos + new Vector2(0f, 0.06f), e.Pos, easeOut);
            e.Go.transform.position = new Vector3(visualPos.x, visualPos.y, 0f);

            // Dark abyssal-crimson silhouette transitioning cleanly to Varehim's active pulse tint
            Color emergeTint = Color.Lerp(
                GameCatalog.Hex("#2e1142"),
                GameCatalog.Hex("#ff385c"),
                Mathf.Clamp01(t / 0.34f));
            Color finalCol = Color.Lerp(emergeTint, e.Sr.color, Mathf.Clamp01((t - 0.18f) / 0.36f));
            finalCol.a = alpha;
            e.Sr.color = finalCol;
            RefineVarehimArrival(e);

            // Smoothly reveal Varehim's ground threat ring & aura once the rift opens
            float ringAlpha = Mathf.Clamp01((t - 0.20f) / 0.28f);
            if (e.AlertRingSr != null)
            {
                Color rc = e.AlertRingSr.color;
                rc.a = ringAlpha;
                e.AlertRingSr.color = rc;
            }
            if (e.AuraSr != null)
            {
                Color ac = e.AuraSr.color;
                ac.a = 0.85f * ringAlpha;
                e.AuraSr.color = ac;
            }
            if (e.SpotlightRig != null && e.SpotlightRig.HaloSr != null)
            {
                Color hc = e.SpotlightRig.HaloSr.color;
                hc.a *= ringAlpha;
                e.SpotlightRig.HaloSr.color = hc;
            }
            if (e.SpotlightRig != null && e.SpotlightRig.RimHighlightSr != null)
            {
                Color rimC = e.SpotlightRig.RimHighlightSr.color;
                rimC.a *= alpha;
                e.SpotlightRig.RimHighlightSr.color = rimC;
                if (alpha <= 0.02f) e.SpotlightRig.RimHighlightSr.enabled = false;
            }
        }

        private void UpdateVarehimPortals(float dt)
        {
            if (_varehimPortals.Count == 0) return;

            for (int i = _varehimPortals.Count - 1; i >= 0; i--)
            {
                VarehimDemonicPortal p = _varehimPortals[i];
                if (p == null || p.RootGo == null)
                {
                    _varehimPortals.RemoveAt(i);
                    continue;
                }

                p.Elapsed += dt;
                if (p.Elapsed >= VarehimPortalTotalDurationSec)
                {
                    Destroy(p.RootGo);
                    _varehimPortals.RemoveAt(i);
                    continue;
                }

                float t = p.Elapsed;
                int portalOrder = ComputePortalSortingOrder(p.Pos, p.LinkedVarehim);

                if (p.GlowSr != null) p.GlowSr.sortingOrder = portalOrder - 3;
                if (p.ShockwaveSr != null) p.ShockwaveSr.sortingOrder = portalOrder - 2;
                if (p.BodySr != null) p.BodySr.sortingOrder = portalOrder - 1;
                if (p.RuneSr != null) p.RuneSr.sortingOrder = portalOrder;
                if (p.SlashSr != null) p.SlashSr.sortingOrder = t < 0.28f ? portalOrder + 1 : portalOrder;
                if (p.BoltLeftSr != null) p.BoltLeftSr.sortingOrder = portalOrder + 1;
                if (p.BoltRightSr != null) p.BoltRightSr.sortingOrder = portalOrder + 1;

                // Animated sprite frames
                int bodyFrame = Mathf.FloorToInt(t * 13f) % 6;
                int runeFrame = Mathf.FloorToInt(t * 10f) % 4;
                int groundFrame = Mathf.FloorToInt(t * 9f) % 4;
                int slashFrame = Mathf.FloorToInt(t * 24f) % 4;

                if (p.BodySr != null) p.BodySr.sprite = VfxSpriteAtlas.GetDemonicPortalBodySprite(bodyFrame);
                if (p.RuneSr != null) p.RuneSr.sprite = VfxSpriteAtlas.GetDemonicPortalRuneRingSprite(runeFrame);
                if (p.GroundPoolSr != null) p.GroundPoolSr.sprite = VfxSpriteAtlas.GetDemonicPortalGroundPoolSprite(groundFrame);
                if (p.SlashSr != null) p.SlashSr.sprite = VfxSpriteAtlas.GetDemonicRiftSlashSprite(slashFrame);

                // Default layer values per phase
                float bodySx = 1f, bodySy = 1f, bodyAlpha = 1f;
                float runeScaleX = 1f, runeScaleY = 1f, runeAlpha = 0f;
                float groundScale = 1f, groundAlpha = 1f;
                float glowSx = 3.2f, glowSy = 4.2f, glowAlpha = 0.55f;
                bool showSlash = false;
                float slashSx = 1f, slashSy = 1f, slashAlpha = 0f;

                if (t < VarehimPortalTearEndSec)
                {
                    // PHASE 1 (0.00s -> 0.25s) : Entaille / Dechirure brutale
                    float u = Mathf.Clamp01(t / VarehimPortalTearEndSec);
                    float easeOut = 1f - (1f - u) * (1f - u) * (1f - u);

                    showSlash = true;
                    slashSx = Mathf.Lerp(0.24f, 1.18f, easeOut);
                    slashSy = Mathf.Lerp(0.16f, 1.24f, easeOut);
                    slashAlpha = 1f;

                    float bodyStart = Mathf.Clamp01((t - 0.11f) / (VarehimPortalTearEndSec - 0.11f));
                    bodySx = Mathf.Lerp(0.05f, 0.46f, bodyStart * bodyStart);
                    bodySy = Mathf.Lerp(0.62f, 0.96f, bodyStart);
                    bodyAlpha = bodyStart > 0.001f ? Mathf.Lerp(0.25f, 0.98f, bodyStart) : 0f;

                    runeScaleX = bodySx * 1.10f;
                    runeScaleY = bodySy * 1.04f;
                    runeAlpha = bodyStart * 0.55f;

                    groundScale = Mathf.Lerp(0.20f, 1.06f, easeOut);
                    groundAlpha = Mathf.Lerp(0.15f, 0.95f, easeOut);

                    glowSx = Mathf.Lerp(1.5f, 3.4f, easeOut);
                    glowSy = Mathf.Lerp(2.0f, 4.3f, easeOut);
                    glowAlpha = Mathf.Lerp(0.25f, 0.68f, easeOut);
                }
                else if (t < VarehimPortalEmergeEndSec)
                {
                    // PHASE 2 (0.25s -> 0.75s) : Ouverture beante & Emergence de Varehim
                    float u = Mathf.Clamp01((t - VarehimPortalTearEndSec) / (VarehimPortalEmergeEndSec - VarehimPortalTearEndSec));
                    float pop = Mathf.Clamp01(u / 0.40f);
                    float easePop = 1f - (1f - pop) * (1f - pop) * (1f - pop);
                    float overshoot = Mathf.Sin(pop * Mathf.PI) * 0.16f;
                    float breath = Mathf.Sin(t * 15f) * 0.035f;

                    bodySx = Mathf.Lerp(0.46f, 1.06f, easePop) + overshoot + breath;
                    bodySy = Mathf.Lerp(0.96f, 1.07f, easePop) + overshoot * 0.45f - breath * 0.5f;
                    bodyAlpha = 1f;

                    runeScaleX = bodySx * 1.04f;
                    runeScaleY = bodySy * 1.03f;
                    runeAlpha = Mathf.Lerp(0.55f, 0.94f, easePop);

                    groundScale = 1.08f + overshoot * 0.5f + Mathf.Sin(t * 11f) * 0.035f;
                    groundAlpha = 0.96f;

                    glowSx = 3.55f + Mathf.Sin(t * 14f) * 0.25f;
                    glowSy = 4.45f + Mathf.Cos(t * 12f) * 0.25f;
                    glowAlpha = 0.62f + Mathf.Sin(t * 18f) * 0.08f;

                    if (t < 0.40f)
                    {
                        float fade = 1f - Mathf.Clamp01((t - 0.25f) / 0.15f);
                        showSlash = true;
                        slashSx = Mathf.Lerp(1.18f, 1.65f, 1f - fade);
                        slashSy = Mathf.Lerp(1.24f, 1.12f, 1f - fade);
                        slashAlpha = fade * fade;
                    }
                }
                else if (t < VarehimPortalInstabilityEndSec)
                {
                    // PHASE 3a (0.75s -> 1.36s) : Instabilite et pulsations demoniaques
                    float u = Mathf.Clamp01((t - VarehimPortalEmergeEndSec) / (VarehimPortalInstabilityEndSec - VarehimPortalEmergeEndSec));
                    float tremor = Mathf.Sin(t * 26f) * (0.035f + u * 0.025f);

                    bodySx = Mathf.Lerp(1.06f, 0.74f, u) + tremor;
                    bodySy = Mathf.Lerp(1.06f, 0.98f, u) - tremor * 0.4f;
                    bodyAlpha = 0.98f;

                    runeScaleX = bodySx * 1.06f;
                    runeScaleY = bodySy * 1.03f;
                    runeAlpha = Mathf.Lerp(0.92f, 0.64f, u) * (0.85f + 0.15f * Mathf.Sin(t * 20f));

                    groundScale = Mathf.Lerp(1.10f, 0.90f, u) + Mathf.Sin(t * 12f) * 0.025f;
                    groundAlpha = Mathf.Lerp(0.94f, 0.76f, u);

                    glowSx = Mathf.Lerp(3.5f, 2.65f, u);
                    glowSy = Mathf.Lerp(4.4f, 3.65f, u);
                    glowAlpha = Mathf.Lerp(0.58f, 0.40f, u);
                }
                else
                {
                    // PHASE 3b (1.36s -> 1.88s) : Pincement & Refermeture sur place autour du centre
                    float u = Mathf.Clamp01((t - VarehimPortalInstabilityEndSec) / (VarehimPortalTotalDurationSec - VarehimPortalInstabilityEndSec));
                    float pinchX = u * u;

                    // La bouche de la faille se referme d'abord horizontalement (gauche/droite vers le centre),
                    // puis la couture verticale se pince symetriquement vers son centre (ne descend pas vers le sol).
                    bodySx = Mathf.Lerp(0.74f, 0.015f, pinchX);
                    bodySy = u < 0.56f
                        ? Mathf.Lerp(0.98f, 1.04f, u / 0.56f)
                        : Mathf.Lerp(1.04f, 0.06f, Mathf.Pow((u - 0.56f) / 0.44f, 1.4f));
                    bodyAlpha = u < 0.72f ? 1f : Mathf.Clamp01(1f - (u - 0.72f) / 0.28f);

                    runeScaleX = Mathf.Lerp(0.78f, 0.04f, pinchX);
                    runeScaleY = Mathf.Lerp(1.00f, 0.16f, u * u);
                    runeAlpha = Mathf.Clamp01((1f - u * 1.25f) * 0.68f);

                    groundScale = Mathf.Lerp(0.90f, 0.18f, u);
                    groundAlpha = Mathf.Clamp01(0.76f * (1f - u) * (1f - u * 0.4f));

                    glowSx = Mathf.Lerp(2.65f, 0.35f, u);
                    glowSy = Mathf.Lerp(3.65f, 0.75f, u);
                    glowAlpha = Mathf.Clamp01(0.42f * (1f - u));

                    // Final incandescent pinch flash needle closing symmetrically at portal center (1.56s -> 1.86s)
                    if (t >= 1.56f && t <= 1.86f)
                    {
                        float fu = Mathf.Clamp01((t - 1.56f) / 0.30f);
                        float peak = Mathf.Sin(fu * Mathf.PI);
                        showSlash = true;
                        slashSx = Mathf.Lerp(0.46f, 0.03f, fu);
                        slashSy = Mathf.Lerp(1.02f, 0.10f, fu * fu);
                        slashAlpha = peak * 0.95f;

                        if (!p.FinalBurstTriggered && t >= 1.66f)
                        {
                            p.FinalBurstTriggered = true;
                            SpawnPortalClosingSparkBurst(p);
                        }
                    }
                }

                // Apply body, rune, ground, glow, and slash transforms
                if (p.BodySr != null)
                {
                    p.BodySr.transform.localScale = new Vector3(bodySx, bodySy, 1f);
                    p.BodySr.color = new Color(1f, 1f, 1f, bodyAlpha);
                }

                if (p.RuneSr != null)
                {
                    p.RuneSr.transform.localScale = new Vector3(runeScaleX, runeScaleY, 1f);
                    p.RuneSr.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 7.5f) * 3.8f);
                    p.RuneSr.color = new Color(1f, 1f, 1f, runeAlpha);
                }

                if (p.GroundPoolSr != null)
                {
                    p.GroundPoolSr.transform.localScale = new Vector3(groundScale, groundScale, 1f);
                    p.GroundPoolSr.color = new Color(1f, 1f, 1f, groundAlpha);
                }

                if (p.GlowSr != null)
                {
                    p.GlowSr.transform.localScale = new Vector3(glowSx, glowSy, 1f);
                    Color gc = Color.Lerp(GameCatalog.Hex("#c026d3"), GameCatalog.Hex("#ef1d42"), 0.45f + 0.35f * Mathf.Sin(t * 11f));
                    gc.a = glowAlpha;
                    p.GlowSr.color = gc;
                }

                if (p.SlashSr != null)
                {
                    p.SlashSr.enabled = showSlash && slashAlpha > 0.01f;
                    if (p.SlashSr.enabled)
                    {
                        p.SlashSr.transform.localScale = new Vector3(slashSx, slashSy, 1f);
                        p.SlashSr.color = new Color(1f, 1f, 1f, slashAlpha);
                    }
                }

                // Dimensional breach shockwave ring (0.20s -> 0.62s)
                if (p.ShockwaveSr != null)
                {
                    if (t >= 0.20f && t <= 0.62f)
                    {
                        float su = (t - 0.20f) / 0.42f;
                        float sEase = 1f - (1f - su) * (1f - su) * (1f - su);
                        p.ShockwaveSr.enabled = true;
                        p.ShockwaveSr.transform.localScale = new Vector3(
                            Mathf.Lerp(0.45f, 2.85f, sEase),
                            Mathf.Lerp(0.65f, 3.65f, sEase),
                            1f);
                        Color sc = Color.Lerp(GameCatalog.Hex("#ff1e42"), GameCatalog.Hex("#c026d3"), su);
                        sc.a = (1f - su) * (1f - su) * 0.85f;
                        p.ShockwaveSr.color = sc;
                    }
                    else
                    {
                        p.ShockwaveSr.enabled = false;
                    }
                }

                // Crackling spatial lightning bolts during Phase 1 tear & Phase 3 instability
                UpdatePortalLightningBolts(p, t, bodySx);

                // Embers, magenta shards & violet wisps
                UpdatePortalEmbers(p, dt, t, portalOrder);
            }
        }

        private static void UpdatePortalLightningBolts(VarehimDemonicPortal p, float t, float bodySx)
        {
            bool tearingWindow = t >= 0.03f && t <= 0.34f;
            bool unstableWindow = t >= 0.80f && t <= 1.54f;
            int tick = Mathf.FloorToInt(t * 18f);

            if (p.BoltLeftSr != null)
            {
                bool active = (tearingWindow && (tick % 2 == 0)) || (unstableWindow && (tick % 5 == 0));
                p.BoltLeftSr.enabled = active;
                if (active)
                {
                    p.BoltLeftSr.sprite = VfxSpriteAtlas.GetDemonicPortalLightningSprite(tick);
                    p.BoltLeftSr.transform.localPosition = new Vector3(-0.32f - bodySx * 0.42f, 0.32f + (tick % 3) * 0.14f, 0f);
                    p.BoltLeftSr.color = new Color(1f, 1f, 1f, tearingWindow ? 0.96f : 0.78f);
                }
            }

            if (p.BoltRightSr != null)
            {
                bool active = (tearingWindow && (tick % 2 == 1)) || (unstableWindow && (tick % 5 == 2));
                p.BoltRightSr.enabled = active;
                if (active)
                {
                    p.BoltRightSr.sprite = VfxSpriteAtlas.GetDemonicPortalLightningSprite(tick + 1);
                    p.BoltRightSr.flipX = true;
                    p.BoltRightSr.transform.localPosition = new Vector3(0.32f + bodySx * 0.42f, 0.38f + ((tick + 1) % 3) * 0.14f, 0f);
                    p.BoltRightSr.color = new Color(1f, 1f, 1f, tearingWindow ? 0.96f : 0.78f);
                }
            }
        }

        private static void SpawnPortalClosingSparkBurst(VarehimDemonicPortal p)
        {
            if (p == null || p.Embers == null) return;
            int burstCount = Mathf.Min(8, p.Embers.Length);
            for (int k = 0; k < burstCount; k++)
            {
                VarehimPortalEmber emb = p.Embers[k];
                if (emb.Sr == null) continue;
                float ang = (k / (float)burstCount) * Mathf.PI * 2f + 0.3f;
                float spd = UnityEngine.Random.Range(2.2f, 4.0f);
                emb.LocalPos = new Vector2(0f, 1.38f);
                emb.Vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd * 0.85f + 0.4f);
                emb.MaxLife = 0.24f;
                emb.Life = 0.24f;
                emb.BaseScale = UnityEngine.Random.Range(0.9f, 1.35f);
                emb.BurstOut = true;
                p.Embers[k] = emb;
            }
        }

        private static void UpdatePortalEmbers(VarehimDemonicPortal p, float dt, float t, int portalOrder)
        {
            if (p.Embers == null) return;
            bool pinching = t >= VarehimPortalInstabilityEndSec && t < 1.66f;
            bool allowRespawn = t < 1.32f;

            for (int k = 0; k < p.Embers.Length; k++)
            {
                VarehimPortalEmber emb = p.Embers[k];
                if (emb.Sr == null) continue;

                emb.Life -= dt;
                if (emb.Life <= 0f)
                {
                    if (allowRespawn)
                    {
                        ResetPortalEmber(ref emb, p.FaceDir, false);
                    }
                    else
                    {
                        emb.Sr.enabled = false;
                        p.Embers[k] = emb;
                        continue;
                    }
                }

                if (pinching && !emb.BurstOut)
                {
                    // Pull remaining wisps inward as the dimensional rift collapses
                    Vector2 toCenter = new Vector2(0f, 1.38f) - emb.LocalPos;
                    emb.Vel = Vector2.Lerp(emb.Vel, toCenter * 5.2f, Mathf.Min(1f, dt * 8f));
                }
                else
                {
                    emb.Vel *= Mathf.Max(0f, 1f - 2.2f * dt);
                    emb.LocalPos.x += Mathf.Sin(t * 9f + k * 1.9f) * 0.45f * dt;
                }

                emb.LocalPos += emb.Vel * dt;
                float prog = 1f - Mathf.Clamp01(emb.Life / Mathf.Max(0.01f, emb.MaxLife));
                float scale = emb.BaseScale * (prog < 0.18f
                    ? Mathf.Lerp(0.45f, 1.15f, prog / 0.18f)
                    : Mathf.Lerp(1.15f, 0.22f, (prog - 0.18f) / 0.82f));
                float alpha = prog < 0.30f ? 1f : Mathf.Clamp01(1f - (prog - 0.30f) / 0.70f);

                emb.Sr.enabled = alpha > 0.02f;
                emb.Sr.sortingOrder = portalOrder + 12;
                emb.Sr.transform.localPosition = new Vector3(emb.LocalPos.x, emb.LocalPos.y, 0f);
                emb.Sr.transform.localScale = Vector3.one * scale;
                emb.Sr.color = new Color(1f, 1f, 1f, alpha);

                p.Embers[k] = emb;
            }
        }
    }
}

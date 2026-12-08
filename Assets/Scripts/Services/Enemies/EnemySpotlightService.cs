using System;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Equipement lumineux attache a un ennemi : cone directionnel au sol, halo contraste,
    /// contour lumineux discret autour de la silhouette et silhouette electrique d'eclair (zero-allocation par frame).
    /// </summary>
    public sealed class EnemySpotlightRig
    {
        public SpriteRenderer ConeSr;
        public SpriteRenderer HaloSr;
        public SpriteRenderer SilhouetteSr;
        public SpriteRenderer RimHighlightSr;
        public Color ConeBaseColor;
        public Color HaloBaseColor;
        public Color RimBaseColor;
        public float ConeBaseAlpha;
        public float HaloBaseAlpha;
        public float RimBaseAlpha;
        public float ConeLength;
        public float ConeWidth;
        public float CurrentAngleDeg;
        public bool AngleInitialized;
        public bool RevealOnLightning;
        public float HaloBaseScale;
        public float PulsePhase;
    }

    /// <summary>
    /// Construit et anime les cones de lumiere directionnels, halos contrastes, contours lumineux discrets
    /// et silhouettes d'eclair des ennemis ainsi que le halo pourpre-or HDR de Morgana.
    /// </summary>
    public static class EnemySpotlightService
    {
        private const float ConeTurnSpeedDegPerSec = 420f;

        private static readonly Color HunterConeCol = GameCatalog.Hex("#7dd3fc");
        private static readonly Color HunterHaloCol = GameCatalog.Hex("#38bdf8");
        private static readonly Color HunterRimCol = GameCatalog.Hex("#7dd3fc");
        private static readonly Color EliteConeCol = GameCatalog.Hex("#fde047");
        private static readonly Color EliteHaloCol = GameCatalog.Hex("#fde047");
        private static readonly Color EliteRimCol = GameCatalog.Hex("#fef08a");
        private static readonly Color ExorcistConeCol = GameCatalog.Hex("#67e8f9");
        private static readonly Color ExorcistHaloCol = GameCatalog.Hex("#67e8f9");
        private static readonly Color ExorcistRimCol = GameCatalog.Hex("#a5f3fc");
        private static readonly Color WolfHaloCol = GameCatalog.Hex("#fb923c");
        private static readonly Color WolfRimCol = GameCatalog.Hex("#fdba74");
        private static readonly Color HoundHaloCol = GameCatalog.Hex("#a3e635");
        private static readonly Color HoundRimCol = GameCatalog.Hex("#bef264");
        private static readonly Color WolfAlphaHaloCol = GameCatalog.Hex("#fb7185");
        private static readonly Color WolfAlphaRimCol = GameCatalog.Hex("#fda4af");
        private static readonly Color WolfBossHaloCol = GameCatalog.Hex("#f97316");
        private static readonly Color WolfBossRimCol = GameCatalog.Hex("#fdba74");
        private static readonly Color VarehimCol = GameCatalog.Hex("#c026d3");
        private static readonly Color VarehimRimCol = GameCatalog.Hex("#e879f9");

        private static readonly Color LightningFlashCol = GameCatalog.Hex("#e0f2fe");
        private static readonly Color FrozenRimTint = GameCatalog.Hex("#bae6fd");

        private static readonly Color MorganaPurpleCol = GameCatalog.Hex("#a855f7");
        private static readonly Color MorganaGoldCol = GameCatalog.Hex("#f5d061");

        private enum HdrMode
        {
            None,
            SubtleRim,
            Glow
        }

        public static EnemySpotlightRig AttachForEnemy(Transform enemyRoot, string kindId, bool isRaidUnit, SpriteRenderer enemySr = null)
        {
            if (enemyRoot == null) return null;

            bool hasCone = false;
            Color coneCol = Color.white;
            float coneLen = 0f;
            float coneWidth = 0f;
            float coneAlpha = 0f;
            HdrMode coneHdr = HdrMode.None;

            bool hasHalo = false;
            string haloKey = null;
            Color haloCol = Color.white;
            float haloAlpha = 0f;
            float haloScale = 1.35f;
            HdrMode haloHdr = HdrMode.None;

            bool hasRim = false;
            Color rimCol = Color.white;
            float rimAlpha = 0f;

            bool revealOnLightning = isRaidUnit;

            if (string.Equals(kindId, "Hunter", StringComparison.OrdinalIgnoreCase))
            {
                hasCone = true;
                coneCol = HunterConeCol;
                coneLen = 4.2f;
                coneWidth = 2.6f;
                coneAlpha = 0.24f;
                coneHdr = HdrMode.SubtleRim;

                hasHalo = true;
                haloKey = "enemy_halo_hunter";
                haloCol = HunterHaloCol;
                haloAlpha = 0.33f;
                haloScale = 0.76f;
                haloHdr = HdrMode.SubtleRim;

                hasRim = true;
                rimCol = HunterRimCol;
                rimAlpha = 0.54f;

                revealOnLightning = true;
            }
            else if (string.Equals(kindId, "HunterElite", StringComparison.OrdinalIgnoreCase))
            {
                hasCone = true;
                coneCol = EliteConeCol;
                coneLen = 5.4f;
                coneWidth = 3.1f;
                coneAlpha = 0.30f;
                coneHdr = HdrMode.SubtleRim;

                hasHalo = true;
                haloKey = "enemy_halo_hunter_elite";
                haloCol = EliteHaloCol;
                haloAlpha = 0.38f;
                haloScale = 0.86f;
                haloHdr = HdrMode.SubtleRim;

                hasRim = true;
                rimCol = EliteRimCol;
                rimAlpha = 0.58f;

                revealOnLightning = true;
            }
            else if (string.Equals(kindId, "Exorcist", StringComparison.OrdinalIgnoreCase))
            {
                hasCone = true;
                coneCol = ExorcistConeCol;
                coneLen = 3.8f;
                coneWidth = 2.8f;
                coneAlpha = 0.26f;
                coneHdr = HdrMode.SubtleRim;

                hasHalo = true;
                haloKey = "enemy_halo_exorcist";
                haloCol = ExorcistHaloCol;
                haloAlpha = 0.36f;
                haloScale = 0.82f;
                haloHdr = HdrMode.Glow;

                hasRim = true;
                rimCol = ExorcistRimCol;
                rimAlpha = 0.54f;

                revealOnLightning = true;
            }
            else if (string.Equals(kindId, "Werewolf", StringComparison.OrdinalIgnoreCase))
            {
                hasHalo = true;
                haloKey = "enemy_halo_werewolf";
                haloCol = WolfHaloCol;
                haloAlpha = 0.30f;
                haloScale = 0.74f;
                haloHdr = HdrMode.SubtleRim;

                hasRim = true;
                rimCol = WolfRimCol;
                rimAlpha = 0.52f;

                revealOnLightning = true;
            }
            else if (string.Equals(kindId, "PackHound", StringComparison.OrdinalIgnoreCase))
            {
                hasHalo = true;
                haloKey = "enemy_halo_pack_hound";
                haloCol = HoundHaloCol;
                haloAlpha = 0.28f;
                haloScale = 0.66f;
                haloHdr = HdrMode.SubtleRim;

                hasRim = true;
                rimCol = HoundRimCol;
                rimAlpha = 0.50f;

                revealOnLightning = true;
            }
            else if (string.Equals(kindId, "WerewolfAlpha", StringComparison.OrdinalIgnoreCase))
            {
                hasHalo = true;
                haloKey = "enemy_halo_werewolf_alpha";
                haloCol = WolfAlphaHaloCol;
                haloAlpha = 0.37f;
                haloScale = 0.88f;
                haloHdr = HdrMode.SubtleRim;

                hasRim = true;
                rimCol = WolfAlphaRimCol;
                rimAlpha = 0.58f;

                revealOnLightning = true;
            }
            else if (string.Equals(kindId, "WerewolfBoss", StringComparison.OrdinalIgnoreCase))
            {
                hasHalo = true;
                haloKey = "enemy_halo_werewolf_boss";
                haloCol = WolfBossHaloCol;
                haloAlpha = 0.41f;
                haloScale = 1.08f;
                haloHdr = HdrMode.SubtleRim;

                hasRim = true;
                rimCol = WolfBossRimCol;
                rimAlpha = 0.62f;

                revealOnLightning = true;
            }
            else if (string.Equals(kindId, "Varehim", StringComparison.OrdinalIgnoreCase))
            {
                hasCone = true;
                coneCol = VarehimCol;
                coneLen = 4.5f;
                coneWidth = 3.2f;
                coneAlpha = 0.28f;
                coneHdr = HdrMode.Glow;

                hasHalo = true;
                haloKey = "enemy_halo_varehim";
                haloCol = VarehimCol;
                haloAlpha = 0.42f;
                haloScale = 1.04f;
                haloHdr = HdrMode.Glow;

                hasRim = true;
                rimCol = VarehimRimCol;
                rimAlpha = 0.60f;
            }

            if (!hasCone && !hasHalo && !hasRim && !revealOnLightning)
                return null;

            EnemySpotlightRig rig = new EnemySpotlightRig
            {
                ConeBaseColor = coneCol,
                HaloBaseColor = haloCol,
                RimBaseColor = rimCol,
                ConeBaseAlpha = coneAlpha,
                HaloBaseAlpha = haloAlpha,
                RimBaseAlpha = rimAlpha,
                ConeLength = coneLen,
                ConeWidth = coneWidth,
                CurrentAngleDeg = 0f,
                AngleInitialized = false,
                RevealOnLightning = revealOnLightning,
                HaloBaseScale = haloScale,
                PulsePhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f)
            };

            if (hasCone)
            {
                GameObject coneGo = new GameObject("SpotlightCone");
                coneGo.transform.SetParent(enemyRoot, false);
                coneGo.transform.localPosition = new Vector3(0f, -0.06f, 0f);

                SpriteRenderer coneSr = coneGo.AddComponent<SpriteRenderer>();
                Sprite coneSprite = VfxMoonlightSprites.GetEnemyLightConeSprite();
                coneSr.sprite = coneSprite;
                coneSr.sortingOrder = -9961;

                float sx = coneLen;
                float sy = coneWidth;
                if (coneSprite != null)
                {
                    Vector3 bSize = coneSprite.bounds.size;
                    if (bSize.x > 0.05f) sx = coneLen / bSize.x;
                    if (bSize.y > 0.05f) sy = coneWidth / bSize.y;
                }
                coneGo.transform.localScale = new Vector3(sx, sy, 1f);

                Color c = coneCol;
                c.a = coneAlpha;
                coneSr.color = c;
                ApplyHdrMode(coneSr, coneHdr);
                rig.ConeSr = coneSr;
            }

            if (hasHalo)
            {
                GameObject haloGo = new GameObject("ContrastHalo");
                haloGo.transform.SetParent(enemyRoot, false);
                haloGo.transform.localPosition = new Vector3(0f, 0.10f, 0f);
                haloGo.transform.localScale = new Vector3(haloScale, haloScale, 1f);

                SpriteRenderer haloSr = haloGo.AddComponent<SpriteRenderer>();
                haloSr.sprite = VfxMoonlightSprites.GetContrastedHaloSprite(haloKey, haloCol, 64);
                haloSr.sortingOrder = -9959;

                // Teinte deja cuite dans le sprite (avec rim blanc HDR) : on pilote uniquement l'alpha
                haloSr.color = new Color(1f, 1f, 1f, haloAlpha);
                ApplyHdrMode(haloSr, haloHdr);
                rig.HaloSr = haloSr;
            }

            if (hasRim)
            {
                GameObject rimGo = new GameObject("SilhouetteRimHighlight");
                rimGo.transform.SetParent(enemyRoot, false);
                rimGo.transform.localPosition = Vector3.zero;
                rimGo.transform.localScale = Vector3.one;

                SpriteRenderer rimSr = rimGo.AddComponent<SpriteRenderer>();
                bool rimMatReady = CrimsonHdrMaterials.ApplyEnemyRim(rimSr);
                if (rimMatReady)
                {
                    if (enemySr != null && enemySr.sprite != null)
                    {
                        rimSr.sprite = enemySr.sprite;
                        rimSr.flipX = enemySr.flipX;
                        rimSr.sortingOrder = enemySr.sortingOrder - 1;
                        rimSr.enabled = enemySr.enabled;
                    }
                    else
                    {
                        rimSr.enabled = false;
                    }
                    rimSr.color = new Color(rimCol.r, rimCol.g, rimCol.b, rimAlpha);
                    rig.RimHighlightSr = rimSr;
                }
                else
                {
                    UnityEngine.Object.Destroy(rimGo);
                }
            }

            if (revealOnLightning)
            {
                GameObject silGo = new GameObject("LightningSilhouette");
                silGo.transform.SetParent(enemyRoot, false);
                silGo.transform.localPosition = new Vector3(0f, -0.05f, 0f);
                silGo.transform.localScale = new Vector3(0.86f, 0.88f, 1f);

                SpriteRenderer silSr = silGo.AddComponent<SpriteRenderer>();
                silSr.sprite = VfxWeatherSprites.GetSilhouetteRevealSprite();
                silSr.sortingOrder = -9957;
                silSr.color = new Color(1f, 1f, 1f, 0f);
                silSr.enabled = false;
                CrimsonHdrMaterials.ApplyGlow(silSr);
                rig.SilhouetteSr = silSr;
            }

            return rig;
        }

        public static void UpdateRig(
            EnemySpotlightRig rig,
            SpriteRenderer enemySr,
            Vector2 moveOrAimDir,
            float dt,
            bool frozen,
            bool retreating,
            float lightningReveal01)
        {
            if (rig == null) return;

            bool enemyVisible = enemySr == null || enemySr.enabled;
            int vfxLevel = CrimsonVfxSettings.VfxLevel;
            bool vfxOff = vfxLevel <= CrimsonVfxSettings.LevelOff;
            float oledMult = CrimsonDisplayProfile.IsOledProfileActive ? 1.12f : 1.0f;

            float stateMul = 1f;
            if (frozen) stateMul *= 0.28f;
            if (retreating) stateMul *= 0.36f;
            if (vfxOff) stateMul *= 0.20f;
            else if (vfxLevel == CrimsonVfxSettings.LevelLow) stateMul *= 0.72f;
            else if (vfxLevel == CrimsonVfxSettings.LevelHigh) stateMul *= 1.08f;

            float now = Time.time;

            if (rig.ConeSr != null)
            {
                if (!enemyVisible || vfxOff)
                {
                    rig.ConeSr.enabled = false;
                }
                else
                {
                    rig.ConeSr.enabled = true;
                    if (moveOrAimDir.sqrMagnitude > 0.0004f)
                    {
                        float targetAngle = Mathf.Atan2(moveOrAimDir.y, moveOrAimDir.x) * Mathf.Rad2Deg;
                        if (!rig.AngleInitialized)
                        {
                            rig.CurrentAngleDeg = targetAngle;
                            rig.AngleInitialized = true;
                        }
                        else if (!frozen)
                        {
                            rig.CurrentAngleDeg = Mathf.MoveTowardsAngle(
                                rig.CurrentAngleDeg,
                                targetAngle,
                                ConeTurnSpeedDegPerSec * Mathf.Max(0f, dt));
                        }
                        rig.ConeSr.transform.localRotation = Quaternion.Euler(0f, 0f, rig.CurrentAngleDeg);
                    }

                    float flicker = 0.93f + 0.07f * Mathf.Sin(now * 4.4f + rig.PulsePhase);
                    Color coneCol = rig.ConeBaseColor;
                    coneCol.a = Mathf.Clamp01(rig.ConeBaseAlpha * stateMul * oledMult * flicker);
                    rig.ConeSr.color = coneCol;
                }
            }

            if (rig.HaloSr != null)
            {
                if (!enemyVisible || vfxOff)
                {
                    rig.HaloSr.enabled = false;
                }
                else
                {
                    rig.HaloSr.enabled = true;
                    float pulse = 0.90f + 0.10f * Mathf.Sin(now * 3.0f + rig.PulsePhase);
                    float haloAlpha = Mathf.Clamp01(rig.HaloBaseAlpha * stateMul * oledMult * pulse);
                    rig.HaloSr.color = new Color(1f, 1f, 1f, haloAlpha);

                    float scale = rig.HaloBaseScale * (0.96f + 0.05f * Mathf.Sin(now * 2.5f + rig.PulsePhase));
                    rig.HaloSr.transform.localScale = new Vector3(scale, scale, 1f);
                }
            }

            if (rig.RimHighlightSr != null)
            {
                bool canShowRim = enemyVisible && enemySr != null && enemySr.sprite != null && enemySr.color.a > 0.02f;
                if (!canShowRim)
                {
                    rig.RimHighlightSr.enabled = false;
                }
                else
                {
                    rig.RimHighlightSr.enabled = true;
                    if (rig.RimHighlightSr.sprite != enemySr.sprite)
                        rig.RimHighlightSr.sprite = enemySr.sprite;
                    rig.RimHighlightSr.flipX = enemySr.flipX;
                    rig.RimHighlightSr.sortingOrder = enemySr.sortingOrder - 1;

                    float reveal = Mathf.Clamp01(lightningReveal01);
                    float rimPulse = 0.90f + 0.10f * Mathf.Sin(now * 2.8f + rig.PulsePhase);
                    float rimStateMul = 1f;
                    if (frozen) rimStateMul *= 0.65f;
                    if (retreating) rimStateMul *= 0.40f;
                    if (vfxOff) rimStateMul *= 0.78f;

                    Color rimCol = rig.RimBaseColor;
                    if (frozen)
                        rimCol = Color.Lerp(rimCol, FrozenRimTint, 0.55f);
                    if (reveal > 0.01f)
                        rimCol = Color.Lerp(rimCol, Color.white, reveal * 0.30f);

                    float rimAlpha = rig.RimBaseAlpha * rimStateMul * rimPulse * enemySr.color.a * (1f + reveal * 0.25f);
                    rimCol.a = Mathf.Clamp01(rimAlpha);
                    rig.RimHighlightSr.color = rimCol;
                }
            }

            if (rig.SilhouetteSr != null)
            {
                float reveal = Mathf.Clamp01(lightningReveal01);
                if (rig.RevealOnLightning && enemyVisible && reveal > 0.01f)
                {
                    rig.SilhouetteSr.enabled = true;
                    if (enemySr != null)
                        rig.SilhouetteSr.sortingOrder = enemySr.sortingOrder - 2;

                    // Le sprite est deja teinte cyan electrique : melange vers blanc brillant au pic de l'eclair
                    Color silCol = Color.Lerp(LightningFlashCol, Color.white, reveal * 0.65f);
                    float vfxMul = vfxOff ? 0.40f : 1.0f;
                    silCol.a = Mathf.Clamp01(Mathf.Lerp(0.24f, 0.92f, reveal) * vfxMul * oledMult);
                    rig.SilhouetteSr.color = silCol;

                    float scalePulse = Mathf.Lerp(0.96f, 1.14f, reveal);
                    rig.SilhouetteSr.transform.localScale = new Vector3(0.86f * scalePulse, 0.88f * scalePulse, 1f);
                }
                else
                {
                    rig.SilhouetteSr.enabled = false;
                }
            }
        }

        public static SpriteRenderer AttachMorganaHalo(Transform morganaRoot)
        {
            if (morganaRoot == null) return null;

            GameObject go = new GameObject("MorganaContrastHalo");
            go.transform.SetParent(morganaRoot, false);
            go.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            go.transform.localScale = new Vector3(0.98f, 0.98f, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = VfxMoonlightSprites.GetContrastedHaloSprite("morgana_eclipse_halo", Color.white, 96);
            sr.sortingOrder = -9945;
            sr.color = new Color(MorganaPurpleCol.r, MorganaPurpleCol.g, MorganaPurpleCol.b, 0.34f);
            CrimsonHdrMaterials.ApplyMagicPulse(sr);
            return sr;
        }

        public static void UpdateMorganaHalo(SpriteRenderer haloSr, float time, Color primaryTint, float eclipseIntensity)
        {
            if (haloSr == null) return;

            int vfxLevel = CrimsonVfxSettings.VfxLevel;
            if (vfxLevel <= CrimsonVfxSettings.LevelOff)
            {
                haloSr.enabled = false;
                return;
            }

            haloSr.enabled = true;
            float ei = Mathf.Clamp01(eclipseIntensity);
            float slowWave = 0.5f + 0.5f * Mathf.Sin(time * 2.6f);
            float fastWave = 0.5f + 0.5f * Mathf.Sin(time * 5.2f + 1.1f);

            Color baseTint = primaryTint.maxColorComponent > 0.05f ? primaryTint : MorganaPurpleCol;
            float goldBlend = fastWave * (0.20f + 0.30f * ei);
            Color finalCol = Color.Lerp(baseTint, MorganaGoldCol, goldBlend);

            float oledMult = CrimsonDisplayProfile.IsOledProfileActive ? 1.14f : 1.0f;
            float vfxScale = vfxLevel == CrimsonVfxSettings.LevelLow ? 0.78f : (vfxLevel == CrimsonVfxSettings.LevelHigh ? 1.10f : 1.0f);
            float alpha = Mathf.Lerp(0.26f, 0.56f, ei) * (0.86f + 0.14f * slowWave) * oledMult * vfxScale;
            finalCol.a = Mathf.Clamp01(alpha);
            haloSr.color = finalCol;

            float scale = Mathf.Lerp(0.92f, 1.28f, ei) * (0.94f + 0.08f * slowWave);
            haloSr.transform.localScale = new Vector3(scale, scale, 1f);
            haloSr.transform.localRotation = Quaternion.Euler(0f, 0f, time * (12f + 18f * ei));
        }

        private static void ApplyHdrMode(SpriteRenderer sr, HdrMode mode)
        {
            switch (mode)
            {
                case HdrMode.Glow:
                    CrimsonHdrMaterials.ApplyGlow(sr);
                    break;
                case HdrMode.SubtleRim:
                    CrimsonHdrMaterials.ApplySubtleRim(sr);
                    break;
            }
        }
    }
}

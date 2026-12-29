using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Visuels de l'autel : jauge de charge lumineuse pulsee et sprite d'ascension.</summary>
    public static class AltarVisualService
    {
        public const float ChargeTime = 0.30f;

        private static readonly Color ChargeCrimson = new Color(0.957f, 0.247f, 0.369f, 0.72f);
        private static readonly Color ChargePeak = new Color(1f, 0.50f, 0.60f, 1f);

        /// <summary>Met a jour la jauge. Retourne true quand la charge est complete (sacrifice a declencher).</summary>
        public static bool TickCharge(SpriteRenderer chargeSr, ref float timer, bool active, float dt)
        {
            if (chargeSr == null) return false;
            if (active)
            {
                timer += dt;
                chargeSr.enabled = true;
                ApplyVisual(chargeSr, timer, dt, true);
                return timer >= ChargeTime;
            }
            timer = Mathf.Max(0f, timer - dt * 2.2f);
            chargeSr.enabled = timer > 0.02f;
            if (chargeSr.enabled) ApplyVisual(chargeSr, timer, dt, false);
            return false;
        }

        private static void ApplyVisual(SpriteRenderer sr, float timer, float dt, bool charging)
        {
            CrimsonHdrMaterials.ApplyMagicPulse(sr);
            float prog = Mathf.Clamp01(timer / ChargeTime);
            // Smooth ease-out expansion with subtle heartbeat pulse as climax nears
            float eased = 1f - (1f - prog) * (1f - prog);
            float pulse = charging ? (1f + Mathf.Sin(Time.time * (10f + prog * 18f)) * (0.04f + 0.05f * prog)) : 1f;
            float radius = WorldConfig.AltarRadius * (0.24f + eased * 0.88f) * pulse;
            sr.transform.localScale = Vector3.one * radius;
            sr.transform.Rotate(0f, 0f, (45f + prog * 190f) * dt * (charging ? 1f : -0.5f));

            Color c = Color.Lerp(ChargeCrimson, ChargePeak, prog * prog);
            c.a = Mathf.Lerp(0.25f, 1f, Mathf.Sqrt(prog));
            sr.color = c;
        }

        public static void RefreshAscension(SpriteRenderer ringSr, SaveState state, ref bool showing, bool force)
        {
            if (ringSr == null || state == null) return;
            bool canAscend = CrimsonBalance.CalcRunPrestigePoints(state, true, false) >= 1;
            if (!force && canAscend == showing) return;
            showing = canAscend;
            ringSr.sprite = GetSealSprite(canAscend);
        }

        /// <summary>Sceau de l'autel au repos, ou celui qui annonce l'Ascension.</summary>
        public static Sprite GetSealSprite(bool ascensionReady)
        {
            return ascensionReady
                ? EnvArtV2.Fit("autel_sceau", 1, PixelSpriteFactory.GetAltarAscensionSprite())
                : EnvArtV2.Fit("autel_sceau", 0, PixelSpriteFactory.GetAltarSprite());
        }

        /// <summary>Sceau au sol pendant un sacrifice : 8 unites de diametre.</summary>
        public static Sprite GetRitualSealSprite()
        {
            return EnvArtV2.Fit("autel_sceau", 1, EnvironmentSpriteAtlas.GetAltarSigilSprite(true));
        }

        public static Sprite GetRitualBeamSprite()
        {
            return EnvArtV2.Fit("rayon_rituel", 0, VfxSpriteAtlas.GetLightBeamSprite());
        }

        /// <summary>
        /// Anneau de couleur (charge, ondes du sacrifice). L'image v2 est blanche : tint rend la couleur
        /// deja peinte dans l'anneau actuel.
        /// </summary>
        public static Sprite GetWaveSprite(Sprite painted, Color color, out Color tint)
        {
            Sprite wave = EnvArtV2.Fit("onde_sacrifice", 0, painted);
            tint = wave != painted ? color : Color.white;
            return wave;
        }

        /// <summary>
        /// Anime le contour protecteur de la zone de sacrifice autour de l'autel.
        /// Desactive durant un duel de Boss (les sceaux brisent temporairement le sanctuaire).
        /// </summary>
        public static void TickSanctuaryAura(
            SpriteRenderer sanctuarySr,
            bool sanctuaryActive,
            bool playerInside,
            bool enemiesActive,
            ref float repelPulse,
            float dt)
        {
            if (sanctuarySr == null) return;

            if (repelPulse > 0f)
                repelPulse = Mathf.Max(0f, repelPulse - dt * 2.8f);

            if (!sanctuaryActive)
            {
                sanctuarySr.enabled = false;
                return;
            }

            sanctuarySr.enabled = true;
            float breathSpeed = playerInside ? 3.2f : 2.1f;
            float breath = Mathf.Sin(Time.time * breathSpeed);
            float scaleMult = 1f + breath * 0.014f + repelPulse * 0.045f;
            sanctuarySr.transform.localScale = Vector3.one * (WorldConfig.AltarSanctuaryRadius * scaleMult);
            sanctuarySr.transform.Rotate(0f, 0f, -dt * (playerInside ? 12f : 7.5f));

            float baseAlpha = playerInside ? 0.94f : (enemiesActive ? 0.80f : 0.62f);
            float alpha = Mathf.Clamp01(baseAlpha + breath * 0.06f + repelPulse * 0.30f);

            Color idleTint = new Color(1f, 0.84f, 0.88f, alpha);
            Color protectedTint = new Color(1f, 0.96f, 0.80f, alpha);
            Color col = Color.Lerp(idleTint, protectedTint, playerInside ? 0.85f : (enemiesActive ? 0.35f : 0f));
            if (repelPulse > 0.01f)
                col = Color.Lerp(col, new Color(1f, 0.98f, 0.82f, 1f), repelPulse * 0.85f);

            sanctuarySr.color = col;
        }
    }
}

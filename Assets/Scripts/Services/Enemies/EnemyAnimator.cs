using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Stateless presentation helpers for enemy renderers (stun, telegraph, sprites, aura, afterimage).</summary>
    public static class EnemyAnimator
    {
        public static void ApplyStunVisual(GameObject go, SpriteRenderer sr, SpriteRenderer auraSr, SpriteRenderer telegraphSr, Vector2 pos, float dt)
        {
            if (telegraphSr != null) telegraphSr.enabled = false;

            float wobble = Mathf.Sin(Time.time * 28f) * 0.08f;
            go.transform.position = new Vector3(pos.x + wobble, pos.y, 0f);
            sr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f);
            sr.color = new Color(0.76f, 0.66f, 1f, 0.92f);
            if (auraSr != null)
            {
                auraSr.transform.Rotate(0f, 0f, dt * 45f);
                auraSr.sortingOrder = sr.sortingOrder - 1;
            }
        }

        public static void ShowTelegraph(SpriteRenderer telegraphSr, Vector2 dir, float offset, float yOffset, float baseScale, float pulseFreq)
        {
            if (telegraphSr == null) return;
            telegraphSr.enabled = true;
            telegraphSr.transform.localPosition = new Vector3(dir.x * offset, dir.y * offset + yOffset, 0f);
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            telegraphSr.transform.rotation = Quaternion.Euler(0f, 0f, ang);
            float tp = baseScale + 0.25f * Mathf.Sin(Time.time * pulseFreq);
            telegraphSr.transform.localScale = Vector3.one * tp;
        }

        public static Sprite SelectSprite(bool isElite, bool isHunter, bool isAlpha, int frame, bool hunterAiming, bool wolfLunging, int powerTier = 0)
        {
            if (isElite) return PixelSpriteFactory.GetHunterEliteSprite(frame, hunterAiming, powerTier);
            if (isHunter) return PixelSpriteFactory.GetHunterSprite(frame, hunterAiming, powerTier);
            if (isAlpha) return PixelSpriteFactory.GetWerewolfAlphaSprite(frame, wolfLunging, powerTier);
            return wolfLunging
                ? PixelSpriteFactory.GetWerewolfLungeSprite(frame, powerTier)
                : PixelSpriteFactory.GetWerewolfSprite(frame, false, powerTier);
        }

        public static void UpdateAura(SpriteRenderer auraSr, SpriteRenderer bodySr, float dt)
        {
            if (auraSr == null) return;
            auraSr.transform.Rotate(0f, 0f, dt * 48f);
            auraSr.sortingOrder = bodySr.sortingOrder - 1;
            float auraPulse = 1.05f + Mathf.Sin(Time.time * 6f) * 0.12f;
            auraSr.transform.localScale = Vector3.one * auraPulse;
        }

        public static Color AfterimageColor(bool isAlpha)
        {
            return isAlpha
                ? new Color(0.95f, 0.14f, 0.28f, 0.58f)
                : new Color(0.98f, 0.36f, 0.14f, 0.52f);
        }

        public static void UpdateAlertRing(SpriteRenderer ringSr, bool strong)
        {
            float pulse = (strong ? 1.38f : 1.25f) + Mathf.Sin(Time.time * 8f) * 0.15f;
            ringSr.transform.localScale = Vector3.one * pulse;
        }
    }
}

using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>GameObjects and renderers built for a freshly spawned enemy.</summary>
    public sealed class EnemyVisualRig
    {
        public GameObject Go;
        public SpriteRenderer Sr;
        public SpriteRenderer RingSr;
        public SpriteRenderer TelegraphSr;
        public SpriteRenderer AuraSr;
    }

    /// <summary>Builds the visual hierarchy (body, threat ring, telegraph, aura) of an enemy.</summary>
    public static class EnemyVisualFactory
    {
        public static EnemyVisualRig Build(string kindName, bool isHunter, bool isElite, bool isAlpha, Vector2 spawnPos)
        {
            string goName = isElite ? "HunterElite"
                : (isHunter ? "VampireHunter"
                : (isAlpha ? "WerewolfAlpha" : "Werewolf"));

            GameObject go = new GameObject(goName);
            go.transform.position = new Vector3(spawnPos.x, spawnPos.y, 0f);
            if (isAlpha) go.transform.localScale = Vector3.one * 1.10f;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (isElite) sr.sprite = PixelSpriteFactory.GetHunterEliteSprite(0, false);
            else if (isHunter) sr.sprite = PixelSpriteFactory.GetHunterSprite(0, false);
            else if (isAlpha) sr.sprite = PixelSpriteFactory.GetWerewolfAlphaSprite(0, false);
            else sr.sprite = PixelSpriteFactory.GetWerewolfSprite(0, false);

            GameObject ringGo = new GameObject("ThreatRing");
            ringGo.transform.SetParent(go.transform);
            ringGo.transform.localPosition = Vector3.zero;
            SpriteRenderer ringSr = ringGo.AddComponent<SpriteRenderer>();
            Color ringCol = isElite ? GameCatalog.Hex("#f2cc72")
                : (isHunter ? GameCatalog.Hex("#38bdf8")
                : (isAlpha ? GameCatalog.Hex("#ef1d42") : GameCatalog.Hex("#f97316")));
            string ringKey = "ring_" + kindName.ToLowerInvariant();
            ringSr.sprite = PixelSpriteFactory.GetRingSprite(ringKey, 48, new Color(ringCol.r, ringCol.g, ringCol.b, 0.14f), ringCol, 2.5f);
            ringSr.sortingOrder = -9960;

            GameObject teleGo = new GameObject("Telegraph");
            teleGo.transform.SetParent(go.transform);
            teleGo.transform.localPosition = Vector3.zero;
            SpriteRenderer teleSr = teleGo.AddComponent<SpriteRenderer>();
            teleSr.sprite = PixelSpriteFactory.GetLungeTelegraphSprite();
            teleSr.sortingOrder = 5200;
            teleSr.enabled = false;

            SpriteRenderer auraSr = null;
            if (isElite || isAlpha)
            {
                GameObject auraGo = new GameObject("ThreatAura");
                auraGo.transform.SetParent(go.transform);
                auraGo.transform.localPosition = new Vector3(0f, 0.55f, 0f);
                auraSr = auraGo.AddComponent<SpriteRenderer>();
                auraSr.sprite = PixelSpriteFactory.GetThreatSkullAuraSprite();
                auraSr.sortingOrder = -9958;
            }

            return new EnemyVisualRig { Go = go, Sr = sr, RingSr = ringSr, TelegraphSr = teleSr, AuraSr = auraSr };
        }
    }
}

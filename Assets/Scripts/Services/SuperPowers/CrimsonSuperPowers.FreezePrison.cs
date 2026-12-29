using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Gel Glacial : prison de glace (devant et derriere l'ennemi), cercles de menace eteints, aura du vampire givree.</summary>
    public partial class CrimsonCampusManager
    {
        private readonly Dictionary<SpriteRenderer, SpriteRenderer> _icePrisonBacks = new Dictionary<SpriteRenderer, SpriteRenderer>();
        private readonly List<SpriteRenderer> _icePrisonBackTrash = new List<SpriteRenderer>();
        // Etat d'origine des cercles, pour le rendre exactement a la fin du gel
        private readonly Dictionary<SpriteRenderer, bool> _frozenRingWasOn = new Dictionary<SpriteRenderer, bool>();
        private float _freezeAuraBlend;

        private static Sprite GetIcePrisonSprite() => FreezeArt.PrisonPreview();

        private static int GetIcePrisonSize(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.WerewolfBoss:
                case EnemyKind.WerewolfAlpha: return FreezeArt.Giant;
                case EnemyKind.Werewolf:
                case EnemyKind.PackHound: return FreezeArt.Wide;
                default: return FreezeArt.Narrow;
            }
        }

        private void ApplyIcePrison(SpriteRenderer iceSr, SpriteRenderer bodySr, int size, float elapsed, float jolt01)
        {
            if (iceSr == null || bodySr == null) return;
            // La glace jaillit quand la crete visible arrive, pas avant
            Vector2 feet = iceSr.transform.parent != null ? iceSr.transform.parent.position : iceSr.transform.position;
            float age = Mathf.Min(elapsed, _freezeWaveElapsed - FrostCrestArrival(feet));
            _icePrisonBacks.TryGetValue(iceSr, out SpriteRenderer back);
            if (age < 0f)
            {
                iceSr.enabled = false;
                if (back != null) back.enabled = false;
                return;
            }
            // Le parent peut etre agrandi (alpha, boss) : la glace garde la finesse du jeu, posee au sol
            Transform tr = iceSr.transform;
            float parentScale = tr.parent != null ? Mathf.Abs(tr.parent.localScale.x) : 1f;
            tr.localPosition = Vector3.zero;
            tr.localScale = Vector3.one / Mathf.Max(0.1f, parentScale);
            int frame = FreezeArt.PrisonFrame(age, _freezeCrackStage, Mathf.Repeat(bodySr.GetInstanceID() * 0.37f, 2f));
            iceSr.sprite = FreezeArt.PrisonFront(size, frame);
            iceSr.flipX = bodySr.flipX;
            iceSr.sortingOrder = bodySr.sortingOrder + 2;
            iceSr.enabled = true;
            iceSr.color = Color.white;

            if (back == null)
            {
                GameObject go = new GameObject("IcePrisonBack");
                go.transform.SetParent(tr, false);
                back = go.AddComponent<SpriteRenderer>();
                back.enabled = false;
                _icePrisonBacks[iceSr] = back;
            }
            if (!back.enabled) SpawnPrisonBirthPuffs(feet, size);
            back.sprite = FreezeArt.PrisonBack(size, frame);
            back.flipX = iceSr.flipX;
            back.sortingOrder = bodySr.sortingOrder - 1;
            back.enabled = true;
        }

        // La glace peut etre cachee ailleurs (fuite, victoire) ou detruite avec l'ennemi : le fond suit toujours
        private void SyncIcePrisonBacks(bool hideAll)
        {
            if (_icePrisonBacks.Count == 0) return;
            _icePrisonBackTrash.Clear();
            foreach (KeyValuePair<SpriteRenderer, SpriteRenderer> kv in _icePrisonBacks)
            {
                if (kv.Key == null || kv.Value == null) _icePrisonBackTrash.Add(kv.Key);
                else if (hideAll || !kv.Key.enabled) kv.Value.enabled = false;
            }
            for (int i = 0; i < _icePrisonBackTrash.Count; i++) _icePrisonBacks.Remove(_icePrisonBackTrash[i]);
        }

        private void HideFrozenEnemyRings(EnemyEntity e)
        {
            HideFrozenRing(e.AlertRingSr);
            HideFrozenRing(e.AuraSr);
        }

        private void HideFrozenRing(SpriteRenderer sr)
        {
            if (sr == null) return;
            if (!_frozenRingWasOn.ContainsKey(sr)) _frozenRingWasOn[sr] = sr.enabled;
            sr.enabled = false;
        }

        private void RestoreFrozenRings()
        {
            foreach (KeyValuePair<SpriteRenderer, bool> kv in _frozenRingWasOn)
                if (kv.Key != null && kv.Value) kv.Key.enabled = true;
            _frozenRingWasOn.Clear();
        }

        // Appele apres la couleur normale de l'aura : bleu pale et attenuee pendant le gel, retour doux ensuite
        private void ApplyFreezeAuraVisual(SpriteRenderer auraSr, float dt)
        {
            bool on = IsFreezeSuperActive();
            _freezeAuraBlend = Mathf.MoveTowards(_freezeAuraBlend, on ? 1f : 0f, dt * (on ? 5f : 1.6f));
            if (auraSr == null || _freezeAuraBlend <= 0.001f) return;
            float k = _freezeAuraBlend * _freezeAuraBlend * (3f - 2f * _freezeAuraBlend);
            auraSr.color = Color.Lerp(auraSr.color, new Color(0.62f, 0.92f, 1f, 0.34f), k);
        }
    }
}

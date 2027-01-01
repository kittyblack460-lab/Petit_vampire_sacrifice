using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Applique le contour et l'effet papier choisis dans Options, onglet Design.</summary>
    public partial class CrimsonCampusManager
    {
        private const float ContourHoldTime = 0.25f;
        private bool _contourWasActive;
        private static int _contourHeldCount; // images gardees un instant de plus (controle des captures)
        private static int _contourRawCount;  // images montrees sans effet

        private struct ContourMemory { public Sprite Sprite; public float Time; }
        // Dernier dessin pret de chaque personnage : garde un instant pendant le calcul d'une nouvelle pose, sinon l'effet clignote
        private static readonly System.Collections.Generic.Dictionary<SpriteRenderer, ContourMemory> ContourLast =
            new System.Collections.Generic.Dictionary<SpriteRenderer, ContourMemory>();

        private void SetCharacterContour(int style, int paper)
        {
            CharacterContour.Set(style, paper);
            LateUpdateCharacterContour();
            _audio?.Play("click");
        }

        // Apres toutes les animations : chaque personnage affiche la version redessinee de son image du moment
        private void LateUpdateCharacterContour()
        {
            CharacterContour.Purge();
            DirectionalArt.Tick();
            VampireDressArt.Purge();
            bool active = CharacterContour.Active;
            if (!active && !_contourWasActive) return;
            _contourWasActive = active;
            if (!active || ContourLast.Count > 400) ContourLast.Clear();

            bool scene = (_isDead && _deathArt) || (_ascArt && IsAscensionAnimActive());
            if (!IsDashNeonShown()) ApplyContour(_playerSr, true, GetContourMood(), !scene);
            WarmupVampireContour();
            for (int i = 0; i < _roamingGirls.Count; i++)
            {
                GirlEntity g = _roamingGirls[i];
                ApplyContour(g?.Sr);
                g?.RoseFx?.SyncRim(g.Sr);
            }
            for (int i = 0; i < _followers.Count; i++) ApplyContour(_followers[i]?.Sr);
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null) continue;
                ApplyContour(e.Sr);
                EnemySpotlightService.SyncRim(e.SpotlightRig, e.Sr);
            }
            ApplyContour(_bossSr);
            ApplyContour(_morganaAntagSr);
            // Les doubles suivent Morgana, sinon le contour trahirait la vraie
            for (int i = 0; i < _morganaMirages.Count; i++) ApplyContour(_morganaMirages[i]?.Sr);
        }

        private int _contourWarmupIndex;
        private int _contourWarmupKey = -1;

        // Dessine d'avance le contour des images du vampire, une par une : sans cela, une scene s'affiche d'abord sans contour
        private void WarmupVampireContour()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            int key = VampireDressArt.WornVersion * 1000000 + GetActiveWardrobeRebirthIndex() * 100000 + VampireLookArt.Look * 10000 + CharacterContour.Style * 100 + CharacterContour.Paper;
            if (key != _contourWarmupKey)
            {
                _contourWarmupKey = key;
                _contourWarmupIndex = 0;
            }
            if (_contourWarmupIndex < 0) return;
            Sprite next = VampireAnimArt.Available ? VampireAnimArt.GetForWarmup(_contourWarmupIndex, VampireRebirthArt.Find(WardrobeCatalog.ResolveRebirth(_state).Id).Clip) : null;
            if (next == null)
            {
                _contourWarmupIndex = -1;
                return;
            }
            CharacterContour.Resolve(next, true, 0, out bool pending);
            if (!pending) _contourWarmupIndex++;
#endif
        }

        // Scenes : chaque image compte, on prepare les suivantes et on ne garde jamais une ancienne pose
        private void PrepareVampireScene(VampireAnimArt.Clip clip, int frame)
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            int mood = GetContourMood();
            for (int i = frame + 1; i <= frame + 3 && i < clip.Count; i++) CharacterContour.Resolve(VampireAnimArt.Get(clip, i), true, mood);
#endif
        }

        private static void ApplyContour(SpriteRenderer sr, bool isVampire = false, int mood = 0, bool hold = true)
        {
            if (sr == null || sr.sprite == null) return;
            Sprite next = CharacterContour.Resolve(sr.sprite, isVampire, mood, out bool pending);
            if (pending)
            {
                if (hold && ContourLast.TryGetValue(sr, out ContourMemory last) && last.Sprite != null && Time.unscaledTime - last.Time < ContourHoldTime)
                {
                    sr.sprite = last.Sprite;
                    _contourHeldCount++;
                }
                else _contourRawCount++;
                return;
            }
            if (CharacterContour.Active) ContourLast[sr] = new ContourMemory { Sprite = next, Time = Time.unscaledTime };
            if (next != null && next != sr.sprite) sr.sprite = next;
        }

        // Contour reactif : or pendant un super-pouvoir, rouge quand une etudiante est sous le charme du vampire
        private int GetContourMood()
        {
            if (CharacterContour.Style != ContourPainter.Reactive) return 0;
            if (IsAnySuperPowerActive()) return 2;
            return IsPlayerCharming() ? 1 : 0;
        }

        // Onde de charme en cours, ou etudiante sous le charme a portee
        private bool IsPlayerCharming()
        {
            if (_pulseWaveAlpha > 0f) return true;
            float range = GetCharmAuraRadius();
            for (int i = 0; i < _roamingGirls.Count; i++)
            {
                GirlEntity g = _roamingGirls[i];
                if (g != null && g.CharmProgress > 0f && (g.Pos - _playerPos).sqrMagnitude < range * range) return true;
            }
            return false;
        }
    }
}

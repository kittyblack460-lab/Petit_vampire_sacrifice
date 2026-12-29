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
            bool active = CharacterContour.Active;
            if (!active && !_contourWasActive) return;
            _contourWasActive = active;
            if (!active || ContourLast.Count > 400) ContourLast.Clear();

            ApplyContour(_playerSr, true, GetContourMood());
            for (int i = 0; i < _roamingGirls.Count; i++) ApplyContour(_roamingGirls[i]?.Sr);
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

        private static void ApplyContour(SpriteRenderer sr, bool isVampire = false, int mood = 0)
        {
            if (sr == null || sr.sprite == null) return;
            Sprite next = CharacterContour.Resolve(sr.sprite, isVampire, mood, out bool pending);
            if (pending)
            {
                if (ContourLast.TryGetValue(sr, out ContourMemory last) && last.Sprite != null && Time.unscaledTime - last.Time < ContourHoldTime)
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

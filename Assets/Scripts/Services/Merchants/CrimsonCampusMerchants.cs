using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // PNJ PERMANENT DU CAMPUS : MORGANA, MAGE LUNAIRE (LUNE ETERNELLE)
        // =====================================================================
        private const float MerchantInteractRadius = 3.2f;
        private const float MerchantClickRadius = 4.5f;
        private const float MerchantClickHitRadius = 1.45f;
        private const float MerchantLabelRange = 14f;

        private GameObject _morganaGo;
        private SpriteRenderer _morganaSr;
        private GameObject _morganaAuraGo;
        private SpriteRenderer _morganaAuraSr;

        private float _merchantAnimTimer;
        private int _merchantAnimFrame;
        private float _morganaAwakenFlash;
        private bool _morganaWasAwakeVisual;

        private Vector2 GetMorganaPos() => WorldConfig.AltarPos + new Vector2(0f, 6.45f);

        private void InitCampusMerchants()
        {
            if (_morganaGo != null) Destroy(_morganaGo);
            if (_morganaAuraGo != null) Destroy(_morganaAuraGo);

            _morganaGo = null; _morganaSr = null;
            _morganaAuraGo = null; _morganaAuraSr = null;
            _merchantAnimTimer = 0f; _merchantAnimFrame = 0;
            _morganaAwakenFlash = 0f;
            _morganaWasAwakeVisual = false;
        }

        private void UpdateCampusMerchants(float dt)
        {
            // Morgana et l'onglet Lune sont retires pour un gameplay epure (Boutique + Eternel + Jauge 10T)
        }

        private void ApplyCampusMerchantVisuals(float dt)
        {
            Vector2 mPos = GetMorganaPos();
            bool morganaAwake = IsMoonTabUnlocked();
            if (morganaAwake && !_morganaWasAwakeVisual)
            {
                _morganaWasAwakeVisual = true;
                _morganaAwakenFlash = 1f;
                SpawnBurst(mPos + Vector2.up * 0.75f, 14, GameCatalog.Hex("#c084fc"));
            }
            if (_morganaAwakenFlash > 0f)
                _morganaAwakenFlash = Mathf.Max(0f, _morganaAwakenFlash - dt * 1.4f);

            float mBob = Mathf.Sin(_merchantAnimTimer * 2.5f) * 0.10f;
            _morganaGo.transform.position = new Vector3(mPos.x, mPos.y + mBob, 0f);
            if (_morganaSr != null)
            {
                _morganaSr.sortingOrder = Mathf.RoundToInt(-mPos.y * 100f);
                _morganaSr.color = morganaAwake
                    ? Color.Lerp(Color.white, new Color(0.95f, 0.85f, 1f, 1f), _morganaAwakenFlash)
                    : new Color(0.68f, 0.58f, 0.84f, 0.42f);
            }

            if (_morganaAuraGo != null && _morganaAuraSr != null)
            {
                bool bossReady = morganaAwake && IsCurrentSealReadyForBoss();
                float wave = 0.5f + 0.5f * Mathf.Sin(_merchantAnimTimer * 3.8f);
                float scale = !morganaAwake ? 1.32f : (bossReady ? (2.05f + 0.30f * wave) : (1.68f + 0.15f * wave));
                _morganaAuraGo.transform.position = new Vector3(mPos.x, mPos.y + 0.25f, 0f);
                _morganaAuraGo.transform.localScale = new Vector3(scale, scale, 1f);

                if (!morganaAwake)
                {
                    _morganaAuraSr.color = new Color(0.60f, 0.42f, 0.88f, 0.18f);
                }
                else if (bossReady)
                {
                    Color c = Color.Lerp(GameCatalog.Hex("#ef1d42"), GameCatalog.Hex("#f2cc72"), wave);
                    c.a = 0.70f + 0.25f * wave;
                    _morganaAuraSr.color = c;
                }
                else
                {
                    Color c = Color.Lerp(GameCatalog.Hex("#a855f7"), GameCatalog.Hex("#f2cc72"), wave * 0.35f);
                    c.a = 0.44f + 0.16f * wave + _morganaAwakenFlash * 0.35f;
                    _morganaAuraSr.color = c;
                }
            }
        }

        private bool TryInteractCampusMerchant()
        {
            return false;
        }

        private void OpenMerchantPanel(int merchantId)
        {
            OpenGrimoireTab(GrimoireTabShop);
            _audio?.Play("click");
        }

        private void CloseDrawerAndMerchant()
        {
            if (_drawerOpen)
                _drawerClosedThisFrame = true;
            _drawerOpen = false;
            _bookSwipe = default;
            _touchScrollCandidate = false;
            ResetGrimoireHoldState();
        }

        private void DrawMerchantWorldLabels()
        {
            // Morgana retiree
        }

        private void DrawMerchantMinimapMarkers(float ix, float iy, float ih, float sx, float sy, float alphaMult)
        {
            // Morgana retiree
        }
    }
}

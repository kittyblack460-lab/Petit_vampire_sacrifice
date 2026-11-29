using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // PNJ PERMANENT DU CAMPUS : MORGANA, MAGE LUNAIRE (LUNE ETERNELLE)
        // =====================================================================
        // 0 = Grimoire [B / SEL] (Boutique & Eternel), 3 = Morgana (Lune Eternelle & Boss)
        private int _activeMerchantPanel;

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
            _morganaWasAwakeVisual = IsMoonTabUnlocked();

            Vector2 mPos = GetMorganaPos();
            _morganaGo = new GameObject("CampusMerchant_Morgana");
            _morganaGo.transform.position = new Vector3(mPos.x, mPos.y, 0f);
            _morganaGo.transform.localScale = new Vector3(1.12f, 1.12f, 1f);
            _morganaSr = _morganaGo.AddComponent<SpriteRenderer>();
            _morganaSr.sprite = MorganaMageSprite.GetSprite(0);
            _morganaSr.sortingOrder = Mathf.RoundToInt(-mPos.y * 100f);

            _morganaAuraGo = new GameObject("CampusMerchantAura_Morgana");
            _morganaAuraGo.transform.position = new Vector3(mPos.x, mPos.y + 0.25f, 0f);
            _morganaAuraSr = _morganaAuraGo.AddComponent<SpriteRenderer>();
            _morganaAuraSr.sprite = VfxSpriteAtlas.GetSoftGlowSprite("morgana_glow", new Color(0.75f, 0.45f, 0.98f, 0.68f), 64);
            _morganaAuraSr.sortingOrder = -9966;

            ApplyCampusMerchantVisuals(0f);
        }

        private void UpdateCampusMerchants(float dt)
        {
            if (_morganaGo == null) return;

            _merchantAnimTimer += dt;
            int nextFrame = Mathf.FloorToInt(_merchantAnimTimer * 2.1f) % 2;
            if (nextFrame != _merchantAnimFrame || (_morganaSr != null && _morganaSr.sprite == null))
            {
                _merchantAnimFrame = nextFrame;
                if (_morganaSr != null)
                    _morganaSr.sprite = MorganaMageSprite.GetSprite(_merchantAnimFrame);
            }

            ApplyCampusMerchantVisuals(dt);

            if (!_isDead && !_drawerOpen && !_mysteryModalOpen && !_showConfirmModal
                && _cam != null && Input.GetMouseButtonDown(0) && !IsPointerOverUi())
            {
                Vector3 wp = _cam.ScreenToWorldPoint(Input.mousePosition);
                Vector2 clickPos = new Vector2(wp.x, wp.y);
                Vector2 mPos = GetMorganaPos();

                if (Vector2.Distance(clickPos, mPos + Vector2.up * 0.65f) <= MerchantClickHitRadius
                    && Vector2.Distance(_playerPos, mPos) <= MerchantClickRadius)
                {
                    _pointerTarget = null;
                    if (IsMoonTabUnlocked())
                        OpenMerchantPanel(3);
                    else
                        ShowMorganaDormantToast();
                }
            }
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
            if (_state == null || _isDead || _mysteryModalOpen || _showConfirmModal)
                return false;

            float dMorgana = Vector2.Distance(_playerPos, GetMorganaPos());
            if (dMorgana <= MerchantInteractRadius)
            {
                if (IsMoonTabUnlocked())
                    OpenMerchantPanel(3);
                else
                    ShowMorganaDormantToast();
                return true;
            }

            return false;
        }

        private void ShowMorganaDormantToast()
        {
            _audio?.Play("click");
            ShowToast(CrimsonLoc.Pick(
                "Morgana s'eveille a 350 Sang sur la run (ou 2 missions) pour ouvrir la Lune Eternelle",
                "Morgana awakens at 350 run Blood (or 2 missions) to open the Eternal Moon",
                "Morgana despierta con 350 Sangre en la partida (o 2 misiones) para abrir la Luna Eterna"));
        }

        private void OpenMerchantPanel(int merchantId)
        {
            _activeMerchantPanel = merchantId;
            _drawerOpen = true;
            _shopScroll.y = 0f;
            _grimoireFocusIdx = 0;
            _pointerTarget = null;
            _audio?.Play("click");
        }

        private void CloseDrawerAndMerchant()
        {
            _drawerOpen = false;
            _activeMerchantPanel = 0;
        }

        private void DrawMerchantWorldLabels()
        {
            if (_cam == null || _state == null) return;

            Vector2 pos = GetMorganaPos();
            float dist = Vector2.Distance(_playerPos, pos);
            if (dist > MerchantLabelRange) return;

            Vector3 worldPt = new Vector3(pos.x, pos.y + 2.15f, 0f);
            Vector3 sp = _cam.WorldToScreenPoint(worldPt);
            if (sp.z <= 0f) return;

            Vector2 uiPt = WorldToUiPoint(worldPt);
            bool awake = IsMoonTabUnlocked();
            bool close = dist <= MerchantInteractRadius;
            float fade = close ? 1f : Mathf.Clamp01((MerchantLabelRange - dist) / 4f) * 0.85f;

            string txt;
            Color col;

            if (!awake)
            {
                txt = CrimsonLoc.Pick("MORGANA (350 Sang)", "MORGANA (350 Blood)", "MORGANA (350 Sangre)");
                col = new Color(0.82f, 0.72f, 0.96f, fade * 0.82f);
            }
            else if (close)
            {
                txt = IsCurrentSealReadyForBoss()
                    ? CrimsonLoc.Pick("[E / A] LUNE - BOSS PRET !", "[E / A] MOON - BOSS READY!", "[E / A] LUNA - JEFE LISTO!")
                    : CrimsonLoc.Pick("[E / A] LUNE & SCEAUX", "[E / A] MOON & SEALS", "[E / A] LUNA Y SELLOS");
                col = GameCatalog.Hex("#f2cc72");
            }
            else
            {
                txt = CrimsonLoc.Pick("MORGANA - MAGE LUNAIRE", "MORGANA - LUNAR MAGE", "MORGANA - MAGA LUNAR");
                col = new Color(0.84f, 0.64f, 1.0f, fade);
            }

            DrawShadowedWorldLabel(new Rect(uiPt.x - 130f, uiPt.y - 13f, 260f, 26f), txt, col);
        }

        private void DrawMerchantMinimapMarkers(float ix, float iy, float ih, float sx, float sy, float alphaMult)
        {
            if (_whiteTex == null) return;

            bool morganaAwake = IsMoonTabUnlocked();
            bool morganaBoss = morganaAwake && IsCurrentSealReadyForBoss();
            Color baseCol = morganaBoss ? GameCatalog.Hex("#f2cc72") : GameCatalog.Hex("#c084fc");
            float visibility = morganaAwake ? 0.95f : 0.40f;

            Vector2 worldPos = GetMorganaPos();
            float mx = ix + worldPos.x * sx;
            float my = iy + ih - worldPos.y * sy;
            Color prev = GUI.color;

            if (morganaBoss)
            {
                float wave = Mathf.Repeat(Time.unscaledTime * 1.4f, 1f);
                float ringS = 4.5f + wave * 6.5f;
                GUI.color = new Color(baseCol.r, baseCol.g, baseCol.b, (1f - wave) * 0.55f * alphaMult);
                GUI.DrawTexture(new Rect(mx - ringS * 0.5f, my - ringS * 0.5f, ringS, ringS), _whiteTex);
            }

            GUI.color = new Color(0.06f, 0.02f, 0.08f, visibility * 0.9f * alphaMult);
            GUI.DrawTexture(new Rect(mx - 3f, my - 3f, 6f, 6f), _whiteTex);

            GUI.color = new Color(baseCol.r, baseCol.g, baseCol.b, visibility * alphaMult);
            GUI.DrawTexture(new Rect(mx - 2f, my - 2f, 4f, 4f), _whiteTex);

            GUI.color = prev;
        }
    }
}

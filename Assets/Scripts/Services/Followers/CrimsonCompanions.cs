using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Persistent Post-Game companions accompanying the Vampire King across all maps:
    /// - Nightmare (Extra Map 1 reward): loyal black cat with glowing red eyes (+5% Blood).
    /// - Bat Entourage (Extra Map 2 reward): 3 sleek little vampire bats gently orbiting the player (+3% Speed).
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private const int EntourageBatCount = 3;

        private GameObject _nightmareGo;
        private SpriteRenderer _nightmareSr;
        private SpriteRenderer _nightmareGlowSr;
        private Vector2 _nightmarePos;
        private float _nightmareWalkT;
        private bool _nightmareFacingLeft;
        private bool _nightmareInitialized;

        private readonly GameObject[] _entourageBatGos = new GameObject[EntourageBatCount];
        private readonly SpriteRenderer[] _entourageBatSrs = new SpriteRenderer[EntourageBatCount];
        private float _entourageOrbitT;

        private void InitCompanions()
        {
            SyncCompanionVisuals(snapToPlayer: true);
        }

        private void CleanupCompanions()
        {
            if (_nightmareGo != null)
            {
                Destroy(_nightmareGo);
                _nightmareGo = null;
            }
            _nightmareSr = null;
            _nightmareGlowSr = null;
            _nightmareInitialized = false;

            for (int i = 0; i < EntourageBatCount; i++)
            {
                if (_entourageBatGos[i] != null)
                {
                    Destroy(_entourageBatGos[i]);
                    _entourageBatGos[i] = null;
                }
                _entourageBatSrs[i] = null;
            }
        }

        private void SyncCompanionVisuals(bool snapToPlayer)
        {
            bool wantNightmare = _state != null && _state.nightmareUnlocked;
            bool wantBats = _state != null && _state.batEntourageUnlocked;

            if (wantNightmare)
            {
                if (_nightmareGo == null)
                {
                    _nightmareGo = new GameObject("Companion_NightmareCat");
                    _nightmareSr = _nightmareGo.AddComponent<SpriteRenderer>();
                    _nightmareSr.sprite = CompanionSpriteService.GetNightmareCatSprite(0, true);
                    _nightmareGo.transform.localScale = Vector3.one * 0.96f;

                    GameObject glowGo = new GameObject("NightmareCrimsonGlow");
                    glowGo.transform.SetParent(_nightmareGo.transform, false);
                    glowGo.transform.localPosition = new Vector3(0f, 0.25f, 0f);
                    glowGo.transform.localScale = Vector3.one * 1.15f;
                    _nightmareGlowSr = glowGo.AddComponent<SpriteRenderer>();
                    _nightmareGlowSr.sprite = VfxSpriteAtlas.GetSoftGlowSprite(
                        "nightmare_cat_glow",
                        new Color(0.95f, 0.14f, 0.34f, 0.26f),
                        48);
                    _nightmareGlowSr.sortingOrder = -9950;
                    _nightmareInitialized = false;
                }

                if (snapToPlayer || !_nightmareInitialized)
                {
                    _nightmarePos = _playerPos + new Vector2(-1.15f, -0.35f);
                    _nightmareGo.transform.position = new Vector3(_nightmarePos.x, _nightmarePos.y, 0f);
                    _nightmareInitialized = true;
                }
            }
            else if (_nightmareGo != null)
            {
                Destroy(_nightmareGo);
                _nightmareGo = null;
                _nightmareSr = null;
                _nightmareGlowSr = null;
                _nightmareInitialized = false;
            }

            if (wantBats)
            {
                for (int i = 0; i < EntourageBatCount; i++)
                {
                    if (_entourageBatGos[i] == null)
                    {
                        GameObject go = new GameObject("Companion_EntourageBat_" + i);
                        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                        sr.sprite = CompanionSpriteService.GetRoyalBatSprite(i);
                        go.transform.localScale = Vector3.one * 0.78f;
                        _entourageBatGos[i] = go;
                        _entourageBatSrs[i] = sr;
                    }
                }
            }
            else
            {
                for (int i = 0; i < EntourageBatCount; i++)
                {
                    if (_entourageBatGos[i] != null)
                    {
                        Destroy(_entourageBatGos[i]);
                        _entourageBatGos[i] = null;
                        _entourageBatSrs[i] = null;
                    }
                }
            }
        }

        private void UpdateCompanions(float dt)
        {
            if (_state == null) return;
            SyncCompanionVisuals(snapToPlayer: false);

            bool hideCompanions = _isDead || IsPlayerClimbingOrDropping() || IsAscensionAnimActive();

            // 1. Nightmare (loyal black cat with red eyes)
            if (_nightmareGo != null && _nightmareSr != null)
            {
                _nightmareGo.SetActive(!hideCompanions);
                if (!hideCompanions)
                {
                    Vector2 behindDir = new Vector2(-Mathf.Cos(_facingAngle), -Mathf.Sin(_facingAngle));
                    Vector2 sideDir = new Vector2(-behindDir.y, behindDir.x);
                    Vector2 target = _playerPos + behindDir * 1.15f + sideDir * 0.55f;

                    Vector2 toTarget = target - _nightmarePos;
                    float dist = toTarget.magnitude;
                    bool moving = dist > 0.22f;

                    if (dist > 14f)
                    {
                        _nightmarePos = target;
                    }
                    else if (moving)
                    {
                        float spd = Mathf.Max(GetPlayerSpeed() * 1.14f, 6.2f);
                        float step = Mathf.Min(dist, spd * dt);
                        _nightmarePos += (toTarget / dist) * step;
                        _nightmareWalkT += dt * 10.5f;
                        if (Mathf.Abs(toTarget.x) > 0.06f)
                            _nightmareFacingLeft = toTarget.x < 0f;
                    }

                    int frame = moving
                        ? (Mathf.FloorToInt(_nightmareWalkT) % 4)
                        : (Mathf.FloorToInt(Time.time * 1.8f) % 2);
                    _nightmareSr.sprite = CompanionSpriteService.GetNightmareCatSprite(frame, !moving);
                    _nightmareSr.flipX = _nightmareFacingLeft;
                    _nightmareSr.sortingOrder = Mathf.RoundToInt(-_nightmarePos.y * 100f) + 2;

                    float hop = moving ? Mathf.Abs(Mathf.Sin(_nightmareWalkT * Mathf.PI * 0.5f)) * 0.08f : 0f;
                    _nightmareGo.transform.position = new Vector3(_nightmarePos.x, _nightmarePos.y + hop, 0f);

                    if (_nightmareGlowSr != null)
                    {
                        float p = 0.72f + 0.28f * Mathf.Sin(Time.time * 4.5f);
                        _nightmareGlowSr.color = new Color(1f, 0.24f, 0.42f, 0.28f * p);
                    }
                }
            }

            // 2. Royal Bat Entourage (3 small bats cleanly orbiting player)
            _entourageOrbitT += dt;
            for (int i = 0; i < EntourageBatCount; i++)
            {
                GameObject go = _entourageBatGos[i];
                SpriteRenderer sr = _entourageBatSrs[i];
                if (go == null || sr == null) continue;

                go.SetActive(!hideCompanions);
                if (hideCompanions) continue;

                float phase = i * (Mathf.PI * 2f / EntourageBatCount);
                float ang = _entourageOrbitT * 2.15f + phase;
                float rx = 1.42f + 0.14f * Mathf.Sin(_entourageOrbitT * 1.6f + phase);
                float ry = 0.72f;
                float liftY = 1.05f + 0.22f * Mathf.Sin(_entourageOrbitT * 3.8f + phase * 1.5f);

                float x = _playerPos.x + Mathf.Cos(ang) * rx;
                float y = _playerPos.y + liftY + Mathf.Sin(ang) * ry;
                go.transform.position = new Vector3(x, y, 0f);

                int batFrame = Mathf.FloorToInt(_entourageOrbitT * 14f + i * 2) % 4;
                sr.sprite = CompanionSpriteService.GetRoyalBatSprite(batFrame);
                sr.flipX = Mathf.Sin(ang) > 0f;
                // Orbit cleanly in front when below player, behind when above
                sr.sortingOrder = Mathf.RoundToInt(-(_playerPos.y + Mathf.Sin(ang) * 0.55f) * 100f) + 8;
            }
        }
    }
}

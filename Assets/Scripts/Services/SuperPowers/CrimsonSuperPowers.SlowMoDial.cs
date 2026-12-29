using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Temps Ralenti : cadran en relief pose au sol. Il s'ouvre dans l'onde de depart et se referme d'un coup a la fin.
        private const int SlowMoClockFaceOrder = -9976; // au sol : sous les zones de danger et les personnages
        private const float SlowMoClockFadeSec = 0.20f;
        private const float SlowMoDialAlpha = 0.72f;
        private const float SlowMoFlashSec = 0.40f;

        private readonly SpriteRenderer[] _slowMoDial = new SpriteRenderer[6];
        private const int DialFace = 0, DialGears = 1, DialLit = 2, DialShadow = 3, DialHand = 4, DialFlash = 5;
        private Material _slowMoDialMat;
        private bool _slowMoDialClosing;
        private float _slowMoFlashTime = -1f;
        private bool _slowMoFlashEnter;
        private float _slowMoGearPhase;
        private static readonly int SlowMoDialShape = Shader.PropertyToID("_Dial");
        private static readonly string[] SlowMoDialNames = { "Face", "Gears", "Numeral", "HandShadow", "Hand", "Flash" };

        private void EnsureSlowMoWorldVeils()
        {
            if (_slowMoDial[0] != null) return;
            _slowMoDialMat = SlowMoArt.LoadMaterial("CrimsonTimeDial", null);
            for (int i = 0; i < _slowMoDial.Length; i++)
            {
                _slowMoDial[i] = CreateSlowMoBadgePart("SlowMoClock" + SlowMoDialNames[i], i == DialFace ? SlowMoArt.GetDial() : null);
                _slowMoDial[i].sortingOrder = SlowMoClockFaceOrder + i;
                if (_slowMoDialMat != null && i != DialFlash) _slowMoDial[i].sharedMaterial = _slowMoDialMat;
            }
        }

        private void HideSlowMoWorldVeils()
        {
            if (!_slowMoDialClosing) SetSlowMoDialVisible(false);
            _slowMoBadgeFade = 0f;
            HideSlowMoTargetBadges();
        }

        private void SetSlowMoDialVisible(bool on)
        {
            for (int i = 0; i < DialFlash; i++)
                if (_slowMoDial[i] != null) _slowMoDial[i].enabled = on;
        }

        private void StartSlowMoDial(bool enter)
        {
            EnsureSlowMoWorldVeils();
            _slowMoDialClosing = !enter;
            _slowMoFlashEnter = enter;
            _slowMoFlashTime = 0f;
        }

        private void ResetSlowMoDial()
        {
            _slowMoDialClosing = false;
            _slowMoFlashTime = -1f;
            _slowMoGearPhase = 0f;
            SetSlowMoDialVisible(false);
            if (_slowMoDial[DialFlash] != null) _slowMoDial[DialFlash].enabled = false;
        }

        private void UpdateSlowMoWorldVeils(bool slowOn, Vector3 camPos, float camW, float camH, float t)
        {
            if (!slowOn || _isDead || _playerGo == null || IsPlayerClimbingOrDropping())
            {
                HideSlowMoWorldVeils();
                return;
            }
            float maxDur = Mathf.Max(0.5f, GetSuperPowerMaxDuration("super_slowmo"));
            float elapsed = Mathf.Max(0f, maxDur - _slowMoTimeLeft);
            float pulse = Mathf.Clamp01(_slowMoClockPulse);

            // Un tour complet dans le sens horaire = la duree du pouvoir, avec un petit ressort a chaque tic
            float turn = Mathf.Clamp01(elapsed / maxDur);
            float spring = pulse * Mathf.Sin((1f - pulse) * Mathf.PI * 2.5f) * 5.2f;
            // L'echappement libere les roues a chaque tic
            _slowMoGearPhase += Time.deltaTime * (5f + 26f * pulse * pulse);
            float hours = turn * 12f;
            DrawSlowMoDial(turn * 360f + spring, Mathf.FloorToInt(hours), 1f - (hours - Mathf.Floor(hours)), pulse, _chronoWaveEnter ? GetChronoWaveRadius() : -1f);

            // Meme angle sur la montre de chaque ennemi ralenti
            _slowMoBadgeFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / SlowMoClockFadeSec))
                * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_slowMoTimeLeft / SlowMoClockFadeSec));
            _slowMoBadgeAngle = turn * 360f;
        }

        // Fermeture (le pouvoir est deja fini) et eclat
        private void LateUpdateSlowMoDial(float dt)
        {
            if (_slowMoDialClosing)
            {
                float radius = _chronoWaveEnter ? -1f : GetChronoWaveRadius();
                if (radius < 0f || _isDead || _playerGo == null)
                {
                    _slowMoDialClosing = false;
                    SetSlowMoDialVisible(false);
                }
                else
                {
                    // Le temps rattrape son retard : l'aiguille file, les roues s'emballent
                    float t = _chronoWaveTime / ChronoWaveExitSec;
                    _slowMoGearPhase += dt * 60f;
                    DrawSlowMoDial(t * t * 540f, 0, 0f, 1f, Mathf.Min(150f, radius));
                }
            }

            if (_slowMoFlashTime < 0f) return;
            SpriteRenderer flash = _slowMoDial[DialFlash];
            float k = _slowMoFlashTime / (_slowMoFlashEnter ? SlowMoFlashSec : SlowMoFlashSec * 0.8f);
            // A la fin, l'eclat attend que le cadran se soit referme
            if (!_slowMoFlashEnter) k = (_slowMoFlashTime - ChronoWaveExitSec * 0.8f) / (SlowMoFlashSec * 0.8f);
            _slowMoFlashTime += dt;
            if (k >= 1f || flash == null || !CrimsonVfxSettings.DecorativeFxEnabled)
            {
                _slowMoFlashTime = -1f;
                if (flash != null) flash.enabled = false;
                return;
            }
            // Au depart derriere le vampire ; a la fin au sol, sous tout le monde
            flash.sortingOrder = _slowMoFlashEnter ? TimeSandOrder - 2 : SlowMoClockFaceOrder + DialFlash;
            flash.enabled = k >= 0f;
            if (k < 0f) return;
            flash.sprite = SlowMoArt.GetFlash(Mathf.FloorToInt((_slowMoFlashEnter ? k : 0.45f + 0.55f * k) * SlowMoArt.FlashFrames));
            flash.transform.position = new Vector3(_playerPos.x, _playerPos.y + (_slowMoFlashEnter ? 0.62f : 0f), 0f);
            flash.color = new Color(1f, 1f, 1f, 0.95f);
        }

        /// <param name="open">Rayon ouvert en pixels ; negatif = entierement ouvert.</param>
        private void DrawSlowMoDial(float handDeg, int hour, float litFade, float pulse, float open)
        {
            if (_slowMoDial[0] == null) return;
            // Jamais d'agrandissement : la taille reste fixe pour que les pixels ne tremblent pas, seul l'eclat bat
            Vector3 pos = new Vector3(_playerPos.x, _playerPos.y, 0f);
            if (_slowMoDialMat != null) _slowMoDialMat.SetVector(SlowMoDialShape, new Vector4(pos.x, pos.y, open < 0f ? 999f : open, 0f));

            float a = SlowMoDialAlpha + 0.08f * pulse;
            PlaceSlowMoDialPart(DialFace, _slowMoDial[DialFace].sprite, pos, new Color(1f, 1f, 1f, a));
            PlaceSlowMoDialPart(DialGears, SlowMoArt.GetGears(_slowMoGearPhase), pos, new Color(1f, 1f, 1f, a));

            Sprite lit = SlowMoArt.GetLitNumeral(hour, out Vector2 off);
            PlaceSlowMoDialPart(DialLit, lit, pos + new Vector3(off.x, off.y, 0f), new Color(1f, 1f, 1f, 0.95f * litFade));

            // L'ombre tombe toujours du meme cote (lune en haut a droite) pendant que l'aiguille tourne
            Sprite hand = SlowMoArt.GetHand(handDeg);
            PlaceSlowMoDialPart(DialShadow, hand, pos + new Vector3(-3f, -4f, 0f) / SlowMoArt.Ppu, new Color(0f, 0f, 0f, 0.42f));
            PlaceSlowMoDialPart(DialHand, hand, pos, new Color(1f, 1f, 1f, 0.90f + 0.10f * pulse));
        }

        private void PlaceSlowMoDialPart(int part, Sprite sprite, Vector3 pos, Color color)
        {
            SpriteRenderer sr = _slowMoDial[part];
            sr.sprite = sprite;
            sr.transform.position = pos;
            sr.color = color;
            sr.enabled = sprite != null && color.a > 0.01f;
        }
    }
}

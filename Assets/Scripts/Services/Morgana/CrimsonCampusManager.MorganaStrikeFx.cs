using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // MOMENTS FORTS DU DUEL : la frappe a l'autel, le changement d'acte, la fin.
        // L'arene est videe de tout danger a ces instants, donc l'ecran peut s'embraser.
        // Colonne de sang -> rayon vers Morgana -> cristal qui explose -> recul.
        // Respecte les reglages d'effets et de secousses.
        // =====================================================================
        private const float MorganaStrikeFxSec = 1.05f;
        private const float MorganaDefeatSec = 4.00f;

        private sealed class MorganaShard
        {
            public Vector2 Pos;
            public Vector2 Vel;
            public float Angle;
            public float Spin;
            public float Size;
            public float Life;
            public float MaxLife;
            public int Variant;
        }

        private static readonly Color MorganaBloodBright = GameCatalog.Hex("#f43f5e");
        private static readonly Color MorganaMoonWhite = GameCatalog.Hex("#fff7e0");

        private float _morganaStrikeFxLeft;
        private float _morganaStrikeFxPower = 1f;
        private Vector2 _morganaRecoil;
        private readonly List<MorganaShard> _morganaShards = new List<MorganaShard>();
        private readonly MorganaGroundCanvas _morganaStrikeCanvas = new MorganaGroundCanvas("MorganaStrike", 5512);

        // Les effets du rituel, coupes pendant le duel, reviennent pour ce moment seulement
        private bool IsMorganaStrikeShow() => _morganaStrikeFxLeft > 0f || IsMorganaHeldByRitual();

        private void StartMorganaStrikeFx(int brokenCrystals, bool finalBlow)
        {
            _morganaStrikeFxLeft = MorganaStrikeFxSec;
            _morganaStrikeFxPower = finalBlow ? 1.6f : (brokenCrystals >= 2 ? 1.3f : 1f);
            Vector2 altar = WorldConfig.AltarPos;
            Vector2 chest = _morganaPos + Vector2.up * GetMorganaChestHeight();

            Vector2 away = _morganaPos - altar;
            away = away.sqrMagnitude > 0.1f ? away.normalized : Vector2.up;
            _morganaRecoil = away * (finalBlow ? 0.6f : 1.5f);

            BreakMorganaCrystals(brokenCrystals);

            // Le cristal vole en eclats de lune, violets et blancs (jamais rouges)
            int count = CrimsonVfxSettings.ScaleCount(finalBlow ? 46 : 20 + brokenCrystals * 6, 8);
            for (int i = 0; i < count; i++)
            {
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float speed = UnityEngine.Random.Range(4f, 12f) * _morganaStrikeFxPower;
                float life = UnityEngine.Random.Range(0.45f, 0.95f);
                _morganaShards.Add(new MorganaShard
                {
                    Pos = chest + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 0.8f,
                    Vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * speed + away * 3f,
                    Angle = ang,
                    Spin = UnityEngine.Random.Range(-14f, 14f),
                    Size = UnityEngine.Random.Range(0.12f, 0.34f),
                    Life = life,
                    MaxLife = life,
                    Variant = i
                });
            }

            _audio?.Play("ice_shatter", 0.9f, brokenCrystals >= 2 ? 0.85f : 1f);
            if (CrimsonVfxSettings.ScreenShakeEnabled) TriggerShake(0.34f, 0.34f * _morganaStrikeFxPower);
            TriggerSacrificeCameraZoomPunch(finalBlow ? 0.87f : 0.92f, finalBlow ? 1.1f : 0.55f);
            TriggerSacrificeHitstop(finalBlow ? 0.90f : 0.16f, finalBlow ? 0.22f : 0.06f);
        }

        private void ClearMorganaStrikeFx()
        {
            _morganaStrikeFxLeft = 0f;
            _morganaRecoil = Vector2.zero;
            _morganaShards.Clear();
            _morganaOneShots.Clear();
            _morganaStrikeCanvas.Destroy();
            _morganaStrikeLayer.Destroy();
        }

        private void UpdateMorganaStrikeFx(float udt)
        {
            _morganaRecoil = Vector2.Lerp(_morganaRecoil, Vector2.zero, Mathf.Min(1f, udt * 3.2f));
            if (_morganaStrikeFxLeft <= 0f && _morganaShards.Count == 0 && _morganaOneShots.Count == 0)
            {
                _morganaStrikeCanvas.Clear();
                _morganaStrikeLayer.Clear();
                return;
            }

            float t = MorganaStrikeFxSec - _morganaStrikeFxLeft;
            bool beamAlive = _morganaStrikeFxLeft > 0f;
            _morganaStrikeFxLeft = Mathf.Max(0f, _morganaStrikeFxLeft - udt);

            _morganaStrikeCanvas.Begin();
            _morganaStrikeLayer.Begin();
            if (beamAlive) DrawMorganaStrikeBeam(t);

            for (int i = _morganaShards.Count - 1; i >= 0; i--)
            {
                MorganaShard s = _morganaShards[i];
                s.Life -= udt;
                if (s.Life <= 0f) { _morganaShards.RemoveAt(i); continue; }
                s.Vel *= Mathf.Max(0f, 1f - udt * 2.4f);
                s.Vel.y -= udt * 7f;
                s.Pos += s.Vel * udt;
                s.Angle += s.Spin * udt;
                float a = Mathf.Clamp01(s.Life / s.MaxLife * 2f);
                _morganaStrikeLayer.Draw(MorganaFxArt.Get("eclats", s.Variant), s.Pos, s.Angle * Mathf.Rad2Deg, s.Size * 3.4f, WithAlpha(Color.white, a), 5514);
            }
            DrawMorganaOneShots(udt);
            _morganaStrikeLayer.End();
            _morganaStrikeCanvas.End(_morganaAntagSr != null ? _morganaAntagSr.sharedMaterial : null);
        }

        private void DrawMorganaStrikeBeam(float t)
        {
            Vector2 altar = WorldConfig.AltarPos + Vector2.up * 0.3f;
            Vector2 chest = _morganaPos + _morganaRecoil + Vector2.up * GetMorganaChestHeight();
            float fade = Mathf.Clamp01((MorganaStrikeFxSec - t) / 0.45f);
            float grow = Mathf.Clamp01(t / 0.09f);
            float flicker = 1f + 0.12f * Mathf.Sin(t * 90f);
            float w = _morganaStrikeFxPower * flicker * Mathf.Lerp(0.15f, 1f, fade);

            // Colonne de sang qui jaillit de l'Autel
            Color tint = new Color(1f, 1f, 1f, fade);
            float colW = 0.92f * w;
            _morganaStrikeLayer.Column(MorganaFxArt.Loop("colonne_sang", t, 20f), altar, Mathf.Lerp(2f, 15f, grow), colW, tint, 5512);
            _morganaStrikeCanvas.Disc(altar, 3.2f * w, WithAlpha(MorganaMoonWhite, 0.65f * fade), WithAlpha(MorganaBloodBright, 0f));

            // Rayon vers Morgana, puis eclat a l'impact
            Vector2 to = chest - altar;
            float len = to.magnitude * Mathf.Clamp01(t / 0.12f);
            if (len > 0.2f) _morganaStrikeLayer.Strip(MorganaFxArt.Loop("rayon_sang", t, 22f), altar, to.normalized, len, w, tint, 5513);
            if (t > 0.10f)
            {
                _morganaStrikeCanvas.Disc(chest, 2.6f * w, WithAlpha(MorganaMoonWhite, 0.55f * fade), WithAlpha(MorganaBloodBright, 0f));
                if (t < 0.90f) _morganaStrikeLayer.Draw(MorganaFxArt.Once("frappe_impact", (t - 0.10f) / 0.80f), chest, 0f, 1.25f * _morganaStrikeFxPower, Color.white, 5515);
            }
        }

        // ------------------------------------------------------------------ FIN

        // Coup fatal au ralenti, elle tombe a genoux, puis se disperse. Le couronnement suit.
        private void UpdateMorganaDefeat(float realDt)
        {
            float before = _morganaModeElapsed;
            _morganaModeElapsed += realDt;
            float t = _morganaModeElapsed;
            float collapse = 1f - Mathf.Clamp01((t - 1.4f) / 1.8f);
            Vector2 jitter = t < 0.55f
                ? new Vector2(Mathf.Sin(t * 165f), Mathf.Cos(t * 142f)) * (0.16f * (1f - t / 0.55f))
                : Vector2.zero;

            if (MorganaUsesBossArt)
            {
                UpdateMorganaDuelVisuals(realDt, 1f, 0f, jitter);
            }
            else
            {
                // Dessins sans pose de defaite : elle s'eleve et s'efface
                float rise = Mathf.Clamp01((t - 0.9f) / 2.6f);
                UpdateMorganaDuelVisuals(realDt, 1f - rise * rise, EaseOutCubic(rise) * 2.8f, jitter);
            }
            if (_morganaAntagSr != null && t < 0.55f)
            {
                Color c = Color.Lerp(Color.white, MorganaGoalGold, 0.5f + 0.5f * Mathf.Sin(t * 40f));
                _morganaAntagSr.color = new Color(c.r, c.g, c.b, _morganaAntagSr.color.a);
            }
            _morganaArenaScene?.Collapse(Mathf.Clamp01((t - 0.9f) / 1.7f));
            FadeMorganaGroundRing(_morganaPortalGo, _morganaPortalSr, collapse);
            FadeMorganaGroundRing(_morganaAntagAuraGo, _morganaAntagAuraSr, collapse);

            // Derniers sursauts de lumiere pendant la chute
            Vector2 body = _morganaPos + Vector2.up * GetMorganaChestHeight();
            if (CrossedMorganaTime(before, t, 0.95f))
            {
                _audio?.Play("boss_hit");
                SpawnBurst(body, 14, MorganaSignatureViolet);
            }
            if (CrossedMorganaTime(before, t, 2.15f))
            {
                _audio?.Play("ice_shatter");
                SpawnMorganaGoldenGleam(body, 9.5f, 1.2f, 0.65f);
                if (CrimsonVfxSettings.ScreenShakeEnabled) TriggerShake(0.30f, 0.26f);
            }
            if (t > 2.0f && t < 3.6f && UnityEngine.Random.value < realDt * 14f)
                SpawnBurst(_morganaPos + new Vector2(UnityEngine.Random.Range(-1.4f, 1.4f), UnityEngine.Random.Range(0.3f, 3.6f)), 2, UnityEngine.Random.value < 0.5f ? MorganaGoalGold : MorganaSignatureViolet);

            UpdateMorganaShockwaves(realDt);
            if (t < MorganaDefeatSec) return;

            bool wasNgPlus = _morganaIsNgPlusDuel;
            SpawnMorganaGoldenGleam(body, 7f, 0.78f, 0.55f);
            _morganaEclipseBlend = 0f;
            DestroyMorganaVisuals();
            ClearMorganaDuelHazards();
            _morganaMode = MorganaMode.Inactive;
            if (_state != null) _state.morganaFinalDuelPending = false;
            if (wasNgPlus)
                TriggerExtraMapSpellBreakVictory();
            else
                TriggerEternalNightVictory();
        }

        private static bool CrossedMorganaTime(float before, float now, float mark) => before < mark && now >= mark;

        private static void FadeMorganaGroundRing(GameObject go, SpriteRenderer sr, float keep)
        {
            if (go == null || sr == null) return;
            go.transform.localScale *= keep;
            Color c = sr.color;
            sr.color = new Color(c.r, c.g, c.b, c.a * keep);
        }

        // Ciel d'eclipse : fort au changement d'acte, simple bordure violette en acte III, rien pendant les actes I et II
        private void GetMorganaEclipseSky(out int phase, out float intensity)
        {
            phase = 0;
            intensity = 0f;
            if (_morganaMode == MorganaMode.PhaseTransition)
            {
                float q = Mathf.Clamp01(_morganaModeElapsed / Mathf.Max(0.1f, _morganaTransitionDuration));
                phase = 3;
                intensity = Mathf.Sin(q * Mathf.PI) * (_morganaTargetPhase >= 3 ? 1f : 0.75f);
                if (_morganaTargetPhase >= 3) intensity = Mathf.Max(intensity, q * 0.38f);
            }
            else if (_morganaMode == MorganaMode.DuelActive && _morganaDuelPhase >= 3)
            {
                phase = 2;
                intensity = 0.38f;
            }
        }
    }
}

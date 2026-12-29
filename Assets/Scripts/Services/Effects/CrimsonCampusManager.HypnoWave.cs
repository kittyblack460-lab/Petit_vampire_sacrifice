using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Onde Hypnotique+ : yeux en spirale et leger balancement des etudiantes touchees. Purement visuel :
    /// aucune position ni statistique n'est modifiee. La grande spirale violette au sol a ete retiree a la
    /// demande de la creatrice (elle donnait le tournis) ; l'onde rose du Baiser montre deja la portee.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private const float HypnoGrowTime = 0.62f; // temps que met l'onde pour atteindre sa portee
        private const float HypnoGazeLife = 1.15f;
        private const int HypnoMaxGazes = 40;
        private const float HypnoSwayDegrees = 6.5f;

        // Regard hypnotise : garde la fille elle-meme, donc la suit quand elle change de liste
        private sealed class HypnoGaze
        {
            public GirlEntity Girl;
            public float Age; // negatif tant que l'onde n'est pas arrivee jusqu'a elle
            public SpriteRenderer LeftEye;
            public SpriteRenderer RightEye;
        }

        private Transform _hypnoEyeRoot;
        private readonly List<HypnoGaze> _hypnoGazes = new List<HypnoGaze>(HypnoMaxGazes);
        private readonly Stack<HypnoGaze> _hypnoGazePool = new Stack<HypnoGaze>(HypnoMaxGazes);

        private void TriggerHypnoWave(Vector2 center, float range)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return;
            int max = CrimsonVfxSettings.ScaleCount(HypnoMaxGazes, 8);
            for (int i = 0; i < _roamingGirls.Count; i++)
            {
                GirlEntity g = _roamingGirls[i];
                float dist = Vector2.Distance(g.Pos, center);
                if (dist > range) continue;
                StartHypnoGaze(g, HypnoGrowTime * 0.55f * (dist / Mathf.Max(0.1f, range)), max);
            }
        }

        private void StartHypnoGaze(GirlEntity girl, float delay, int max)
        {
            for (int i = 0; i < _hypnoGazes.Count; i++)
            {
                if (_hypnoGazes[i].Girl != girl) continue;
                _hypnoGazes[i].Age = Mathf.Min(_hypnoGazes[i].Age, 0.12f); // deja hypnotisee : on prolonge
                return;
            }
            if (_hypnoGazes.Count >= max) return;

            HypnoGaze gaze = _hypnoGazePool.Count > 0 ? _hypnoGazePool.Pop() : CreateHypnoGaze();
            gaze.Girl = girl;
            gaze.Age = -delay;
            _hypnoGazes.Add(gaze);
        }

        private HypnoGaze CreateHypnoGaze()
        {
            if (_hypnoEyeRoot == null)
            {
                _hypnoEyeRoot = new GameObject("HypnoEyes").transform;
                _hypnoEyeRoot.SetParent(transform, false);
            }
            return new HypnoGaze { LeftEye = CreateHypnoEye(), RightEye = CreateHypnoEye() };
        }

        private SpriteRenderer CreateHypnoEye()
        {
            GameObject go = new GameObject("HypnoEye");
            go.transform.SetParent(_hypnoEyeRoot, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.enabled = false;
            return sr;
        }

        private void ReleaseHypnoGaze(int index)
        {
            HypnoGaze gaze = _hypnoGazes[index];
            _hypnoGazes.RemoveAt(index);
            if (gaze.Girl != null && gaze.Girl.Go != null) SwayGirl(gaze.Girl, 0f);
            gaze.Girl = null;
            if (gaze.LeftEye == null || gaze.RightEye == null) return;
            gaze.LeftEye.enabled = false;
            gaze.RightEye.enabled = false;
            _hypnoGazePool.Push(gaze);
        }

        private void ClearHypnoWave()
        {
            for (int i = _hypnoGazes.Count - 1; i >= 0; i--) ReleaseHypnoGaze(i);
        }

        // Meme horloge que les particules : ralentit avec les menus, s'arrete avec la pause
        private void UpdateHypnoWave(float dt)
        {
            for (int i = _hypnoGazes.Count - 1; i >= 0; i--)
            {
                HypnoGaze gaze = _hypnoGazes[i];
                gaze.Age += dt;
                if (gaze.Age >= HypnoGazeLife || gaze.Girl == null || gaze.Girl.Go == null || gaze.Girl.Sr == null)
                    ReleaseHypnoGaze(i);
            }
        }

        // Apres tous les deplacements : les spirales collent aux yeux de l'image affichee
        private void LateUpdateHypnoGazes()
        {
            for (int i = _hypnoGazes.Count - 1; i >= 0; i--)
            {
                HypnoGaze gaze = _hypnoGazes[i];
                GirlEntity g = gaze.Girl;
                if (g == null || g.Go == null || g.Sr == null)
                {
                    ReleaseHypnoGaze(i);
                    continue;
                }

                bool shown = gaze.Age >= 0f && g.Sr.enabled && g.Go.activeInHierarchy && g.Sr.color.a > 0.1f;
                Transform tr = g.Go.transform;
                float life = Mathf.Clamp01(gaze.Age / HypnoGazeLife);
                float envelope = shown ? Mathf.Clamp01(gaze.Age / 0.15f) * Mathf.Clamp01((1f - life) / 0.25f) : 0f;
                SwayGirl(g, Mathf.Sin(gaze.Age * 7.6f) * HypnoSwayDegrees * envelope);

                bool visibleFace = GetHypnoEyeOffsets(g, out Vector2 left, out Vector2 right, out bool single, out bool large);
                gaze.LeftEye.enabled = shown && visibleFace;
                gaze.RightEye.enabled = shown && visibleFace && !single;
                if (!shown || !visibleFace) continue;

                int frame = Mathf.FloorToInt(gaze.Age * 13f);
                Sprite eye = VfxHypnoSprites.GetEye(large, frame);
                // Petit rebond a l'apparition, fermeture rapide a la fin
                float scale = Mathf.Lerp(1.55f, 1f, Mathf.Clamp01(gaze.Age / 0.14f)) * Mathf.Clamp01((HypnoGazeLife - gaze.Age) / 0.09f);
                PlaceHypnoEye(gaze.LeftEye, eye, tr.TransformPoint(left), scale, g.Sr);
                PlaceHypnoEye(gaze.RightEye, eye, tr.TransformPoint(right), scale, g.Sr);
            }
        }

        // Penche l'image autour des pieds ; la barre de charme reste horizontale
        private static void SwayGirl(GirlEntity g, float degrees)
        {
            g.Go.transform.localRotation = Quaternion.Euler(0f, 0f, degrees);
            if (g.BarBgSr != null) g.BarBgSr.transform.rotation = Quaternion.identity;
            if (g.BarFillSr != null) g.BarFillSr.transform.rotation = Quaternion.identity;
        }

        private static void PlaceHypnoEye(SpriteRenderer sr, Sprite sprite, Vector3 pos, float scale, SpriteRenderer body)
        {
            sr.sprite = sprite;
            sr.sortingOrder = body.sortingOrder + 2;
            sr.color = new Color(1f, 1f, 1f, body.color.a);
            sr.transform.position = new Vector3(pos.x, pos.y, 0f);
            sr.transform.localScale = new Vector3(scale, scale, 1f);
        }

        // Centre des yeux par rapport aux pieds, mesure sur chaque planche. Faux si elle est de dos.
        private static bool GetHypnoEyeOffsets(GirlEntity g, out Vector2 left, out Vector2 right, out bool single, out bool large)
        {
            int mode = CharacterDesignArt.Mode;
            if (mode > 0)
            {
                int frame = g.Moving ? (((Mathf.FloorToInt(g.WalkTimer) % 8) + 8) % 8) : 2;
                bool love = g.Following;
                // Tete un pixel plus bas sur ces images de marche
                bool low = mode == 3 && love ? (frame % 4 == 1 || frame % 4 == 2) : frame % 4 < 2;
                float x1, x2, y, half, ppu;
                if (mode == 3) { x1 = love ? 31.5f : 33.5f; x2 = love ? 46.5f : 48.5f; y = love ? 39f : 38.5f; half = 36f; ppu = 40f; }
                else if (mode == 2) { x1 = love ? 28.5f : 27.5f; x2 = x1 + 6f; y = 27f; half = 26f; ppu = 25f; }
                else { x1 = love ? 31.5f : 30.5f; x2 = x1; y = 26f; half = 26f; ppu = 25f; }
                if (low) y -= 1f;
                float side = g.DesignLeft ? -1f : 1f;
                left = new Vector2((x1 - half) * side, y) / ppu;
                right = new Vector2((x2 - half) * side, y) / ppu;
                single = mode == 1;
                large = mode == 3;
                return true;
            }

            GirlDiversity.UnpackVariant(g.Variant, out GirlOrigin _, out GirlBodyType body, out int _);
            GirlBodyMetrics m = GirlDiversity.GetMetrics(body);
            int walk = g.Moving ? g.Frame : 0;
            float eyeY = (m.HeadY + (walk == 1 || walk == 3 ? 1 : 0) + 4f - 3.5f) / 26f;
            single = g.Dir == 2 || g.Dir == 3;
            large = body != GirlBodyType.Slim;
            if (single)
            {
                float x = (m.SideHeadX + m.SideHeadW - 2.5f - 22f) / 26f;
                left = right = new Vector2(g.Dir == 2 ? -x : x, eyeY);
            }
            else
            {
                float x = (body == GirlBodyType.Slim ? 3.5f : 4.5f) / 26f;
                left = new Vector2(-x, eyeY);
                right = new Vector2(x, eyeY);
            }
            return g.Dir != 1;
        }
    }
}

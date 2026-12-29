using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Images du combat de Morgana (Resources/GothicArt/MorganaFx), rendues dans Blender.
    /// Bandes horizontales de cases egales, 37,5 pixels par unite. Sources : Builds/sprites/morgana_fx.
    /// </summary>
    internal static class MorganaFxArt
    {
        internal const float Ppu = 37.5f;

        private struct Sheet
        {
            public int Frames;
            public float FootPx; // hauteur du point d'accroche depuis le bas ; negatif = centre
            public bool Soft;
        }

        private static readonly Dictionary<string, Sheet> Sheets = new Dictionary<string, Sheet>
        {
            // Arene
            { "obelisque_violet", Solid(8, 7f) },
            { "obelisque_bleu", Solid(8, 7f) },
            { "obelisque_rouge", Solid(8, 7f) },
            { "obelisque_ambre", Solid(8, 7f) },
            { "obelisque_chute", Solid(6, 7f) },
            { "obelisque_chute_bleu", Solid(6, 7f) },
            { "obelisque_chute_rouge", Solid(6, 7f) },
            { "obelisque_chute_ambre", Solid(6, 7f) },
            { "obelisque_halo", Glow(1) },
            { "barriere", Glow(8) },
            { "lampadaire_eclipse", Solid(6, 7f) },
            { "brasero_eclipse", Solid(8, 7f) },
            { "braise", Glow(6) },
            // Attaques
            { "orbe", Solid(8) },
            { "orbe_impact", Solid(6) },
            { "lance", Solid(4) },
            { "comete", Solid(6, 48f) },
            { "explosion", Solid(8) },
            { "rayon", Solid(8) },
            { "rayon_source", Solid(6) },
            { "cercle_maudit", Glow(1) },
            { "onde_crete", Solid(6) },
            { "couloir_pointe", Glow(1) },
            // Buts du joueur et cristaux
            { "orbe_or", Solid(8) },
            { "orbe_or_brisee", Solid(8) },
            { "orbe_or_cercle", Glow(1) },
            { "balise", Glow(6, 12f) },
            { "fleche_or", Solid(8) },
            { "cristal_violet", Solid(8) },
            { "cristal_bleu", Solid(8) },
            { "cristal_rouge", Solid(8) },
            { "cristal_ambre", Solid(8) },
            { "cristal_brise", Solid(8) },
            { "chaine", Glow(6) },
            { "autel_scelle", Solid(4) },
            { "autel_ouvert", Glow(6) },
            // Magie de Morgana et frappe du rituel
            { "mandala", Glow(1) },
            { "portail", Glow(1) },
            { "aura", Glow(8) },
            { "charge", Glow(8) },
            { "teleport", Solid(8) },
            { "teleport_marque", Glow(1) },
            { "mirage_aura", Glow(6) },
            { "colonne_sang", Solid(8) },
            { "rayon_sang", Solid(8) },
            { "frappe_impact", Solid(8) },
            { "eclipse_onde", Glow(8) },
            { "eclats", Solid(8) }
        };

        private static readonly Dictionary<string, Sprite[]> Cache = new Dictionary<string, Sprite[]>();

        private static Sheet Solid(int frames, float footPx = -1f) => new Sheet { Frames = frames, FootPx = footPx };
        private static Sheet Glow(int frames, float footPx = -1f) => new Sheet { Frames = frames, FootPx = footPx, Soft = true };

        /// <summary>Toutes les images d'une planche. Tableau vide si elle manque : l'effet n'est pas dessine.</summary>
        internal static Sprite[] Frames(string name)
        {
            if (Cache.TryGetValue(name, out Sprite[] cached) && (cached.Length == 0 || cached[0] != null)) return cached;
            Sprite[] frames = System.Array.Empty<Sprite>();
            Texture2D tex = Sheets.TryGetValue(name, out Sheet s) ? PixelArtCache.LoadArtTex("MorganaFx/" + name) : null;
            if (tex == null)
            {
                Debug.LogError("[MorganaFx] Planche introuvable : " + name);
            }
            else
            {
                // Les lueurs sont lissees ; les objets gardent leurs pixels nets
                tex.filterMode = s.Soft ? FilterMode.Bilinear : FilterMode.Point;
                int w = tex.width / s.Frames;
                Vector2 pivot = new Vector2(0.5f, s.FootPx < 0f ? 0.5f : s.FootPx / tex.height);
                frames = new Sprite[s.Frames];
                for (int f = 0; f < s.Frames; f++)
                    frames[f] = Sprite.Create(tex, new Rect(f * w, 0, w, tex.height), pivot, Ppu, 0, SpriteMeshType.FullRect);
            }
            Cache[name] = frames;
            return frames;
        }

        internal static Sprite Get(string name, int frame = 0)
        {
            Sprite[] f = Frames(name);
            return f.Length == 0 ? null : f[((frame % f.Length) + f.Length) % f.Length];
        }

        internal static Sprite Loop(string name, float time, float fps) => Get(name, Mathf.FloorToInt(time * fps));

        /// <summary>Animation jouee une fois : progress de 0 a 1.</summary>
        internal static Sprite Once(string name, float progress)
        {
            Sprite[] f = Frames(name);
            return f.Length == 0 ? null : f[Mathf.Clamp(Mathf.FloorToInt(progress * f.Length), 0, f.Length - 1)];
        }

        /// <summary>Couleur de lumiere de l'arene selon la carte.</summary>
        internal static string ThemeSuffix(string themeKey)
        {
            switch (themeKey)
            {
                case nameof(NgPlusScenarioKind.HolyFountains): return "_bleu";
                case nameof(NgPlusScenarioKind.HunterSpikes): return "_rouge";
                case nameof(NgPlusScenarioKind.SolarRays): return "_ambre";
                default: return "_violet";
            }
        }

        /// <summary>Dessine une image dans l'interface, sans etirer.</summary>
        internal static void DrawGui(Rect r, Sprite sp)
        {
            if (sp == null) return;
            Rect p = sp.rect;
            float k = Mathf.Min(r.width / p.width, r.height / p.height);
            Rect fit = new Rect(r.center.x - p.width * k * 0.5f, r.center.y - p.height * k * 0.5f, p.width * k, p.height * k);
            GUI.DrawTextureWithTexCoords(fit, sp.texture,
                new Rect(p.x / sp.texture.width, p.y / sp.texture.height, p.width / sp.texture.width, p.height / sp.texture.height));
        }
    }

    /// <summary>
    /// Images redessinees a chaque tour, comme MorganaGroundCanvas : Begin, Draw..., End.
    /// Les afficheurs sont reutilises, rien n'est cree en plein combat une fois la reserve faite.
    /// </summary>
    internal sealed class MorganaFxLayer
    {
        private readonly List<SpriteRenderer> _pool = new List<SpriteRenderer>(64);
        private readonly string _name;
        private GameObject _root;
        private int _used;

        internal MorganaFxLayer(string name) { _name = name; }

        internal void Begin() { _used = 0; }

        internal void Draw(Sprite sprite, Vector2 pos, float angleDeg, Vector2 scale, Color color, int order, bool flipY = false)
        {
            if (sprite == null) return;
            SpriteRenderer sr = Next(sprite, pos, angleDeg, color, order);
            sr.drawMode = SpriteDrawMode.Simple;
            sr.flipY = flipY;
            sr.transform.localScale = new Vector3(scale.x, scale.y, 1f);
        }

        internal void Draw(Sprite sprite, Vector2 pos, float angleDeg, float scale, Color color, int order)
        {
            Draw(sprite, pos, angleDeg, new Vector2(scale, scale), color, order);
        }

        /// <summary>Repete l'image le long d'un segment, sans la deformer. thickness multiplie sa hauteur.</summary>
        internal void Strip(Sprite sprite, Vector2 from, Vector2 dir, float length, float thickness, Color color, int order)
        {
            if (sprite == null || length < 0.05f) return;
            SpriteRenderer sr = Next(sprite, from + dir * (length * 0.5f), Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, color, order);
            sr.flipY = false;
            sr.transform.localScale = new Vector3(1f, thickness, 1f);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(length, sprite.rect.height / sprite.pixelsPerUnit);
        }

        /// <summary>Repete l'image vers le haut depuis un point. width multiplie sa largeur.</summary>
        internal void Column(Sprite sprite, Vector2 foot, float height, float width, Color color, int order)
        {
            if (sprite == null || height < 0.05f) return;
            SpriteRenderer sr = Next(sprite, foot + Vector2.up * (height * 0.5f), 0f, color, order);
            sr.flipY = false;
            sr.transform.localScale = new Vector3(width, 1f, 1f);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(sprite.rect.width / sprite.pixelsPerUnit, height);
        }

        private SpriteRenderer Next(Sprite sprite, Vector2 pos, float angleDeg, Color color, int order)
        {
            if (_root == null)
            {
                _pool.Clear();
                _root = new GameObject(_name);
            }
            if (_used >= _pool.Count)
            {
                GameObject go = new GameObject("Fx");
                go.transform.SetParent(_root.transform, false);
                _pool.Add(go.AddComponent<SpriteRenderer>());
            }
            SpriteRenderer sr = _pool[_used++];
            sr.enabled = true;
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            sr.transform.SetPositionAndRotation(new Vector3(pos.x, pos.y, 0f), Quaternion.Euler(0f, 0f, angleDeg));
            return sr;
        }

        internal void End()
        {
            if (_root == null) return;
            for (int i = _used; i < _pool.Count; i++)
                if (_pool[i].enabled) _pool[i].enabled = false;
        }

        internal void Clear()
        {
            Begin();
            End();
        }

        internal void Destroy()
        {
            if (_root != null) Object.Destroy(_root);
            _root = null;
            _pool.Clear();
            _used = 0;
        }
    }
}

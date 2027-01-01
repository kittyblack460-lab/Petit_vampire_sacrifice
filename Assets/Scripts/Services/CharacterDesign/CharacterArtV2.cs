using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Cadence de marche tiree de la distance parcourue : les pieds suivent le sol, et l'arret passe a la pose d'attente.</summary>
    internal struct WalkCycle
    {
        private const float StillDelay = 0.12f;
        public Vector2 LastPos;
        public float Frames;
        public float Still;

        public bool IsStill => Still > StillDelay;
        public int Frame => Mathf.FloorToInt(Frames);

        /// <summary>stridePx : recul du pied pose, en pixels par image. Au-dela de maxFps, la marche ne s'emballe plus.</summary>
        public void Step(Vector2 pos, float stridePx, float minFps, float maxFps, float dt = -1f)
        {
            if (dt < 0f) dt = Time.deltaTime;
            if (dt <= 0f) return;
            float moved = (pos - LastPos).magnitude;
            LastPos = pos;
            if (moved > 3f) moved = 0f; // teleportation
            Still = moved < 0.15f * dt ? Still + dt : 0f;
            if (IsStill) return;
            Frames = (Frames + Mathf.Clamp(moved * 37.5f / stridePx, minFps * dt, maxFps * dt)) % 840f;
        }
    }

    /// <summary>
    /// Personnages refaits pour la map v2 : affiches seulement sur elle, avec le design "Ameliore".
    /// Planches GothicArt/Characters/V2/nom_animation.png : cases carrees sur une ligne, 37,5 px par unite,
    /// vue de droite, pieds a 6 px du bas. Une planche absente laisse le dessin actuel.
    /// </summary>
    internal static class CharacterArtV2
    {
        internal enum Anim { Walk, Idle, Attack, CharmedWalk, CharmedIdle, Fly, Arrive, Taunt, Cast, Hit, Awaken, Defeat, Windup, Run,
            // Planches v3 : etudiantes, chasseurs, exorciste, Varehim
            Fear, Swoon, Levitate, Aim, Shoot, Reload, ThrowWindup, Throw, Chant, Stunned, Flee, Mock }

        private const float IdleFps = 6f;
        // Longue pose calme, clignement, geste, retour
        private static readonly int[] IdleRhythm = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 2, 2, 2, 3 };
        private const int EnhancedMode = 2;
        private const float Ppu = 37.5f;
        private const float FeetPx = 6f;
        // Le jeu agrandit Fenrir de 1,22 : dessin plus fin d'autant, il garde sa taille et les pixels des autres
        internal const float FenrirPpu = Ppu * 1.22f;
        private const string Folder = "Characters/V2/";
        private static readonly string[] Suffix = { "_marche", "_attente", "_attaque", "_charmee_marche", "_charmee_attente",
            "_vol", "_arrivee", "_moquerie", "_sort", "_touchee", "_eveil", "_defaite", "_prepare", "_course",
            "_peur", "_coup_de_coeur", "_levite", "_vise", "_tire", "_recharge", "_prepare_lance", "_lance", "_incante", "_etourdi", "_fuite", "_nargue" };

        internal static string ClipSuffix(Anim anim) => Suffix[(int)anim];

        private sealed class Sheet
        {
            public Texture2D Tex;
            public int Cell;
            public float Ppu;
            public Sprite[] Right, Left;
        }

        // Par nom, une planche par animation : aucune chaine construite a chaque image
        private static readonly Dictionary<string, Sheet[]> Sheets = new Dictionary<string, Sheet[]>();
        private static string[] _girlNames;

        internal static bool Active => EnvArtV2.WorldActive && CharacterDesignArt.Mode == EnhancedMode;

        internal static Sprite GetGirl(int archetype, bool inLove, bool left, in WalkCycle walk, bool walking)
        {
            if (!Active) return null;
            if (_girlNames == null)
            {
                _girlNames = new string[GameCatalog.GirlTypes.Length];
                for (int i = 0; i < _girlNames.Length; i++) _girlNames[i] = "fille_" + GameCatalog.GirlTypes[i].Id;
            }
            if (archetype < 0 || archetype >= _girlNames.Length) return null;
            string name = _girlNames[archetype];
            if (walking) return Get(name, inLove ? Anim.CharmedWalk : Anim.Walk, walk.Frame, left);
            // Decalage par etudiante : elles ne respirent pas toutes ensemble
            int idle = IdleRhythm[Mathf.FloorToInt(Time.time * IdleFps + walk.Frame * 1.7f + archetype * 3) % IdleRhythm.Length];
            return Get(name, inLove ? Anim.CharmedIdle : Anim.Idle, idle, left);
        }

        internal static Sprite Get(string name, Anim anim, int frame, bool left = false)
        {
            if (!Active) return null;
            if (!Sheets.TryGetValue(name, out Sheet[] set)) Sheets[name] = set = new Sheet[Suffix.Length];
            Sheet sheet = set[(int)anim];
            if (sheet == null) set[(int)anim] = sheet = Load(Folder + name + Suffix[(int)anim], name == "boss_fenrir" ? FenrirPpu : Ppu);
            if (sheet.Tex == null) return null;

            int count = sheet.Right.Length;
            frame = ((frame % count) + count) % count;
            Sprite[] side = left ? sheet.Left : sheet.Right;
            if (side[frame] == null) side[frame] = Cut(sheet, frame, left);
            return side[frame];
        }

        // Calques lumineux nom_animation_lumiere.png : memes cases que la planche, sans contour
        private static readonly Dictionary<string, Sheet[]> Lights = new Dictionary<string, Sheet[]>();

        internal static Sprite GetLight(string name, Anim anim, int frame)
        {
            if (!Active) return null;
            if (!Lights.TryGetValue(name, out Sheet[] set)) Lights[name] = set = new Sheet[Suffix.Length];
            Sheet sheet = set[(int)anim];
            if (sheet == null) set[(int)anim] = sheet = Load(Folder + name + Suffix[(int)anim] + "_lumiere", name == "boss_fenrir" ? FenrirPpu : Ppu);
            if (sheet.Tex == null) return null;
            int count = sheet.Right.Length;
            frame = ((frame % count) + count) % count;
            if (sheet.Right[frame] == null) sheet.Right[frame] = Cut(sheet, frame, false);
            return sheet.Right[frame];
        }

        /// <summary>Nombre d'images, 0 si la planche manque.</summary>
        internal static int FrameCount(string name, Anim anim)
        {
            return Get(name, anim, 0) != null ? Sheets[name][(int)anim].Right.Length : 0;
        }

        private static readonly string[] BossNames = { "boss_valen", "boss_fenrir", "boss_seraphina", "boss_solarius", "boss_avatar" };

        internal static Sprite GetBoss(int index, float animTimer, bool attacking)
        {
            if (!Active || index < 0) return null;
            string name = BossNames[index % BossNames.Length];
            int frame = Mathf.FloorToInt(animTimer);
            Sprite sp = attacking ? Get(name, Anim.Attack, frame) : null;
            return sp != null ? sp : Get(name, Anim.Walk, frame);
        }

        internal static Sprite GetMorgana(MorganaAnimPose pose, int frame)
        {
            Sprite sp = Get("morgana", MorganaAnim(pose), frame);
            return sp != null ? sp : Get("morgana", Anim.Fly, frame);
        }

        private static Anim MorganaAnim(MorganaAnimPose pose)
        {
            switch (pose)
            {
                case MorganaAnimPose.EntranceDescent: return Anim.Arrive;
                case MorganaAnimPose.PunchlineTaunt: return Anim.Taunt;
                case MorganaAnimPose.SpellCast: return Anim.Cast;
                case MorganaAnimPose.HitStagger: return Anim.Hit;
                case MorganaAnimPose.AwakenedPhase3: return Anim.Awaken;
                case MorganaAnimPose.DefeatDissolve: return Anim.Defeat;
                case MorganaAnimPose.PreShootWindup: return Anim.Windup;
                default: return Anim.Fly;
            }
        }

        private static Sheet Load(string path, float ppu)
        {
            Texture2D tex = PixelArtCache.LoadArtTex(path);
            if (tex != null && !tex.isReadable)
            {
                Debug.LogError("[CharacterArtV2] Planche illisible : " + path);
                tex = null;
            }
            Sheet sheet = new Sheet { Tex = tex, Ppu = ppu };
            if (tex == null) return sheet; // retenu : pas de nouvelle recherche a chaque image
            sheet.Cell = tex.height;
            int count = Mathf.Max(1, tex.width / tex.height);
            sheet.Right = new Sprite[count];
            sheet.Left = new Sprite[count];
            return sheet;
        }

        // Petite texture a part : le contour et plusieurs ecrans lisent sprite.texture en entier
        private static Sprite Cut(Sheet sheet, int frame, bool left)
        {
            int cell = sheet.Cell;
            Color[] src = sheet.Tex.GetPixels(frame * cell, 0, cell, cell);
            if (left)
                for (int line = 0; line < cell; line++) System.Array.Reverse(src, line * cell, cell);
            Texture2D tex = PixelDraw.CreateBlank(cell, cell, FilterMode.Point);
            tex.SetPixels(src);
            tex.Apply();
            return PixelDraw.ToSprite(tex, sheet.Ppu, new Vector2(0.5f, FeetPx / cell));
        }
    }
}

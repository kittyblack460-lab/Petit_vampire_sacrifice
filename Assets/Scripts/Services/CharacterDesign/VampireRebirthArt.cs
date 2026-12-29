using Clip = CrimsonCampus.VampireAnimArt.Clip;

namespace CrimsonCampus
{
    internal enum RebirthFx { None, Drops, Burst }

    /// <summary>Moment fort d'un reveil : son, secousse, eclat rouge et effet, cales sur une image.</summary>
    internal readonly struct RebirthBeat
    {
        internal readonly int Frame;
        internal readonly string Sound;
        internal readonly float Shake;
        internal readonly float Flash;
        internal readonly RebirthFx Fx;

        internal RebirthBeat(int frame, string sound, float shake = 0f, float flash = 0f, RebirthFx fx = RebirthFx.None)
        {
            Frame = frame;
            Sound = sound;
            Shake = shake;
            Flash = flash;
            Fx = fx;
        }
    }

    internal sealed class RebirthScene
    {
        internal string Id;
        internal Clip Clip;
        internal int Sign;       // premier signe de vie : fin de la mare seule
        internal int Burst;      // il se libere : le sang jaillit autour de lui
        internal int Peak;       // Rose et annonce de la renaissance
        internal int Poster;     // image fixe dans l'Armoire
        internal float RoseLift; // la Rose reste au-dessus de lui (ailes, cercueil...)
        internal RebirthBeat[] Beats;
    }

    /// <summary>Les quatre reveils du vampire 3D apres une Ascension. Les images et leurs durees viennent de Blender (Builds/sprites/vampire_reveil).</summary>
    internal static class VampireRebirthArt
    {
        private static readonly RebirthScene[] Scenes =
        {
            new RebirthScene
            {
                Id = WardrobeCatalog.DefaultRebirthId,
                Clip = new Clip("resurrection", 144,
                    150, 130, 120, 100, 130, 110, 90, 90, 90, 90, 90, 90, 90, 90, 100, 110, 120, 130, 230, 80, 50, 60, 210, 130, 170, 130, 80, 100, 100, 250, 90, 100, 110, 120, 450),
                Sign = 5, Burst = 20, Peak = 23, Poster = 23, RoseLift = 1.05f,
                Beats = new[]
                {
                    new RebirthBeat(5, "sacrifice_start", 0.08f, 0f, RebirthFx.Drops),
                    new RebirthBeat(20, "splash_breath", 0.20f, 0.30f, RebirthFx.Burst), // la tete part en arriere
                    new RebirthBeat(23, "splash_heartbeat")                            // les yeux s'ouvrent
                }
            },
            new RebirthScene
            {
                Id = "cocoon",
                Clip = new Clip("resurrection_cocon", 144,
                    170, 120, 110, 75, 75, 75, 75, 75, 75, 75, 65, 65, 65, 80, 190, 70, 80, 200, 70, 80, 260, 110, 50, 55, 70, 350, 80, 90, 90, 90, 80, 80, 70, 90, 100, 110, 120, 450),
                Sign = 3, Burst = 22, Peak = 25, Poster = 25, RoseLift = 1.45f,
                Beats = new[]
                {
                    new RebirthBeat(3, "bat_dash", 0f, 0f, RebirthFx.Drops),
                    new RebirthBeat(12, "sacrifice_start", 0.08f),
                    new RebirthBeat(15, "splash_heartbeat"),
                    new RebirthBeat(18, "splash_heartbeat"),
                    new RebirthBeat(23, "sacrifice_boom", 0.22f, 0.32f, RebirthFx.Burst) // les ailes claquent
                }
            },
            new RebirthScene
            {
                Id = "statue",
                Clip = new Clip("resurrection_statue", 144,
                    140, 120, 110, 100, 90, 80, 70, 70, 70, 70, 70, 70, 80, 90, 100, 100, 300, 90, 80, 160, 70, 70, 110, 260, 60, 60, 60, 60, 70, 130, 130, 130, 90, 90, 100, 110, 130, 450),
                Sign = 5, Burst = 25, Peak = 28, Poster = 28, RoseLift = 0.85f,
                Beats = new[]
                {
                    new RebirthBeat(5, "sacrifice_start", 0.08f, 0f, RebirthFx.Drops),
                    new RebirthBeat(17, "ice_crack", 0.06f),
                    new RebirthBeat(21, "ice_crack", 0.08f),
                    new RebirthBeat(23, "splash_heartbeat"),
                    new RebirthBeat(25, "ice_shatter", 0.24f, 0.32f, RebirthFx.Burst) // la croute eclate
                }
            },
            new RebirthScene
            {
                Id = "coffin",
                Clip = new Clip("resurrection_cercueil", 144,
                    170, 130, 110, 80, 70, 70, 70, 70, 70, 100, 80, 130, 200, 50, 50, 190, 50, 50, 50, 110, 60, 110, 120, 50, 50, 70, 430, 50, 340, 70, 60, 80, 200, 90, 80, 100, 80, 80, 80, 100, 120, 450),
                Sign = 3, Burst = 31, Peak = 35, Poster = 28, RoseLift = 0.75f,
                Beats = new[]
                {
                    new RebirthBeat(3, "sacrifice_start", 0.10f, 0f, RebirthFx.Drops),
                    new RebirthBeat(9, "boss_hit", 0.20f),             // le cercueil se cale
                    new RebirthBeat(13, "splash_heartbeat", 0.05f),    // le couvercle tremble
                    new RebirthBeat(16, "splash_heartbeat", 0.10f),
                    new RebirthBeat(23, "sacrifice_boom", 0.18f),      // il s'ouvre
                    new RebirthBeat(27, "splash_breath", 0f, 0.26f),   // les yeux s'ouvrent
                    new RebirthBeat(31, "bat_dash", 0.10f, 0f, RebirthFx.Burst),
                    new RebirthBeat(35, "splash_drip", 0.12f)          // le pied frappe la mare
                }
            }
        };

        internal static RebirthScene Default => Scenes[0];

        /// <summary>Le reveil demande, ou celui par defaut si son nom est inconnu ou si sa planche manque.</summary>
        internal static RebirthScene Find(string id)
        {
            for (int i = 1; i < Scenes.Length; i++)
                if (Scenes[i].Id == id && VampireAnimArt.Get(Scenes[i].Clip, 0) != null) return Scenes[i];
            return Scenes[0];
        }
    }
}

using System;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Composition de la map v2 en plus des donnees communes (Buildings, Surfaces, Trees, Lamps, Props) :
    /// tout ce qui est pose par CrimsonCampusManager.WorldV2. Un element dont le PNG manque n'est pas pose.
    /// </summary>
    public class WorldV2Layout
    {
        /// <summary>Image posee a un endroit precis (medaillon, mur en ruine...). Frame = image de la planche.</summary>
        public struct Spot
        {
            public string Asset;
            public Vector2 Pos;
            public int Frame;
        }

        /// <summary>Morceau anime accroche a un batiment, decale depuis le milieu du bas de la facade.</summary>
        public struct Attachment
        {
            public string BuildingId;
            public string Asset;
            public Vector2 Offset;
        }

        /// <summary>Quartier seme : un nom repete dans Assets sort plus souvent. Density = part des cases remplies.</summary>
        public struct SowZone
        {
            public Rect Area;
            public float Density;
            public string[] Assets;
        }

        /// <summary>Sentiers courbes : points de passage, relies par une courbe douce.</summary>
        public Vector2[][] Trails = Array.Empty<Vector2[]>();
        public Spot[] GroundSpots = Array.Empty<Spot>();
        public Spot[] WallSpots = Array.Empty<Spot>();
        public Attachment[] Attachments = Array.Empty<Attachment>();
        public SowZone[] LawnZones = Array.Empty<SowZone>(); // la premiere zone qui contient le point gagne
        public SowZone Paved;
    }
}

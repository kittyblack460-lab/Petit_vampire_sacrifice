using System;
using UnityEngine;
namespace CrimsonCampus
{
    [Serializable]
    public class BuildingData
    {
        public string Id;
        public string DisplayName;
        public Rect Bounds;
        public Color RoofColor;
        public Color WallColor;
        public Color TrimColor;
        public Color WindowColor;
    }

    [Serializable]
    public class TreeData
    {
        public Vector2 Position;
        public bool IsCrimsonCherry;
    }
}

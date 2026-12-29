using System;

namespace CrimsonCampus
{
    /// <summary>
    /// Registry of all playable map variants (exact same 103.95 x 75.075 world size).
    /// </summary>
    internal static class MapVariantCatalog
    {
        private static MapVariantDefinition[] _all;

        public static MapVariantDefinition[] All
        {
            get
            {
                if (_all == null)
                {
                    _all = new MapVariantDefinition[]
                    {
                        ClassicMapVariant.Get(),
                        CloisterMapVariant.Get(),
                        AlleysMapVariant.Get(),
                        BallroomMapVariant.Get()
                    };
                }
                // Carte principale : version choisie dans Options, onglet Design
                _all[0] = WorldArtSetting.IsV2 ? ClassicMapVariantV2.Get() : ClassicMapVariant.Get();
                return _all;
            }
        }

        public static MapVariantDefinition GetById(string id)
        {
            MapVariantDefinition[] list = All;
            if (!string.IsNullOrEmpty(id))
            {
                for (int i = 0; i < list.Length; i++)
                {
                    if (string.Equals(list[i].Id, id, StringComparison.OrdinalIgnoreCase))
                        return list[i];
                }
            }
            return list[0];
        }

        public static int GetIndex(string id)
        {
            MapVariantDefinition[] list = All;
            if (!string.IsNullOrEmpty(id))
            {
                for (int i = 0; i < list.Length; i++)
                {
                    if (string.Equals(list[i].Id, id, StringComparison.OrdinalIgnoreCase))
                        return i;
                }
            }
            return 0;
        }

        public static string GetAdjacentId(string currentId, int delta)
        {
            MapVariantDefinition[] list = All;
            int idx = GetIndex(currentId);
            int next = (idx + delta) % list.Length;
            if (next < 0) next += list.Length;
            return list[next].Id;
        }
    }
}

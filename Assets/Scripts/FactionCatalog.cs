using UnityEngine;

namespace Yonkers
{
    public static class FactionCatalog
    {
        public const int Count = 3;

        public static string Name(int index)
        {
            if (index == 1) return "MARSHALS";
            if (index == 2) return "LANTERNS";
            return "WARDENS";
        }

        public static string Blurb(int index)
        {
            if (index == 1) return "Dust-orange armor. Holds the roads.";
            if (index == 2) return "Dusk-blue lamps. Watches the fields.";
            return "Olive drab. Keeps the yard.";
        }

        public static Color Color(int index)
        {
            if (index == 1) return new Color(0.78f, 0.46f, 0.22f);
            if (index == 2) return new Color(0.38f, 0.52f, 0.72f);
            return new Color(0.55f, 0.58f, 0.32f);
        }
    }
}

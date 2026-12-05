using UnityEngine;

namespace Yonkers
{
    // Meta branches bought with scrap after a run. They lean toward a fantasy
    // but any save can take any branch.
    public static class SkillTree
    {
        public const int MaxRank = 3;

        public static int Cost(int rank)
        {
            if (rank >= MaxRank) return -1;
            return 16 + rank * 14;
        }

        public static int SightBonus()
        {
            if (GameRoot.I == null || GameRoot.I.meta == null) return 0;
            return GameRoot.I.meta.scoutRank;
        }
    }
}

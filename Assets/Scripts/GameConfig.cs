namespace Yonkers
{
    public enum UnitKind
    {
        Rifle = 0,
        Tank = 1,
        Support = 2
    }

    public enum ZombieKind
    {
        Walker = 0,
        Runner = 1,
        Brute = 2
    }

    public enum BuildMode
    {
        None = 0,
        Wall = 1,
        Turret = 2,
        Rifle = 3,
        Tank = 4,
        Support = 5,
        Cannon = 6,
        Hold = 7
    }

    public enum RunPhase
    {
        Menu = 0,
        Combat = 1,
        Victory = 2,
        Defeat = 3
    }

    // One city block in meters. The avenue on X 11-24 is the only walkable approach.
    public static class GameConfig
    {
        public const int Width = 36;
        public const int Height = 44;
        public const float Cell = 1f;

        public const int StreetMinX = 11;
        public const int StreetMaxX = 24;
        public const int BuildMinZ = 1;
        public const int BuildMaxZ = 12;
        public const int SpawnZ = 41;

        public const int CpX = 16;
        public const int CpZ = 2;
        public const int CpW = 2;
        public const int CpH = 2;

        public const int WallLineZ = 7;

        public const float StartSupplies = 80f;
        public const float WaitIncome = 1.6f;
        public const int KillSupply = 1;

        public const int WallCost = 8;
        public const float WallHp = 300f;

        public const int TurretCost = 40;
        public const float TurretHp = 240f;
        public const float TurretRange = 9.5f;
        public const float TurretDamage = 9f;
        public const float TurretInterval = 0.2f;

        public const int CannonCost = 72;
        public const float CannonHp = 300f;
        public const float CannonRange = 15f;
        public const float CannonDamage = 42f;
        public const float CannonInterval = 1.1f;

        public const float CpHp = 1200f;

        public const float ZombieHp = 24f;
        public const float ZombieSpeed = 2.05f;
        public const float ZombieDps = 12f;
        public const float BiteReach = 1.2f;

        public const int SupplyPerRank = 25;
        public const float GunneryPerRank = 0.15f;

        public static readonly int[] WaveCounts = { 18, 34, 54, 82, 120 };
        public static readonly float[] DelayBefore = { 24f, 28f, 36f, 46f, 58f };
        public static readonly float[] SpawnWindow = { 7f, 9f, 11f, 13f, 16f };

        public static bool IsStreet(int x, int z)
        {
            return x >= StreetMinX && x <= StreetMaxX && z >= 0 && z < Height;
        }

        public static bool IsCrossBand(int z)
        {
            return z >= 19 && z <= 23;
        }

        public static int PerkCost(int rank)
        {
            if (rank >= 3) return -1;
            return 20 + rank * 18;
        }

        public static void UnitStats(UnitKind kind, out float hp, out float range, out float damage, out float interval, out int cost)
        {
            switch (kind)
            {
                case UnitKind.Tank:
                    hp = 460f; range = 12f; damage = 34f; interval = 1.15f; cost = 64;
                    break;
                case UnitKind.Support:
                    hp = 160f; range = 4.5f; damage = 0f; interval = 0.35f; cost = 32;
                    break;
                default:
                    hp = 95f; range = 8.5f; damage = 13f; interval = 0.34f; cost = 16;
                    break;
            }
        }

        public static void MoveStats(UnitKind kind, out float speed, out float leash)
        {
            switch (kind)
            {
                case UnitKind.Tank:
                    speed = 2.15f; leash = 16f;
                    break;
                case UnitKind.Support:
                    speed = 3.05f; leash = 10f;
                    break;
                default:
                    speed = 3.35f; leash = 13f;
                    break;
            }
        }
    }
}

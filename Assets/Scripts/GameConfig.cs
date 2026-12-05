using UnityEngine;

namespace Yonkers
{
    public enum UnitKind
    {
        Rifle = 0,
        Tank = 1,
        Support = 2,
        Scout = 3,
        Gunship = 4,
        Fighter = 5,
        Artillery = 6,
        Engineer = 7,
        Mortar = 8,
        Bomber = 9
    }

    public enum ProducerKind
    {
        None = 0,
        Airport = 1,
        Barracks = 2,
        Plant = 3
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
        Hold = 7,
        Raise = 8,
        Lower = 9,
        Upgrade = 10,
        Airport = 11,
        Barracks = 12,
        Plant = 13,
        Mine = 14,
        Slow = 15,
        Clear = 16,
        Ditch = 17
    }

    public enum Stance
    {
        Hold = 0,
        Chase = 1,
        AttackMove = 2
    }

    public enum RunPhase
    {
        Splash = 0,
        MainMenu = 1,
        Settings = 2,
        FactionSelect = 3,
        Menu = 4,
        Combat = 5,
        Victory = 6,
        Defeat = 7,
        MapSelect = 8,
        PlaceBase = 9
    }

    public enum MapPreset
    {
        Farmland = 0,
        Hills = 1,
        Swamp = 2,
        Bottleneck = 3
    }

    // Open farm. The command post sits in the middle. The yard around it is the build area.
    public static class GameConfig
    {
        public const int Width = 56;
        public const int Height = 68;
        public const float Cell = 1f;
        public const float HeightStep = 0.5f;
        public const int MaxHeight = 5;

        // Scenic center of a generated map. The player's post is not tied to it.
        public const int WorldX = 26;
        public const int WorldZ = 32;
        public const int WorldMinX = 20;
        public const int WorldMaxX = 33;
        public const int WorldMinZ = 26;
        public const int WorldMaxZ = 39;

        public static int BuildMinX = 20;
        public static int BuildMaxX = 33;
        public static int BuildMinZ = 26;
        public static int BuildMaxZ = 39;

        public static int CpX = 26;
        public static int CpZ = 32;
        public const int CpW = 2;
        public const int CpH = 2;
        public static bool HasBase;

        public static int YardMinX = 21;
        public static int YardMaxX = 32;
        public static int YardMinZ = 27;
        public static int YardMaxZ = 38;

        public const float StartSupplies = 280f;

        public static void PlaceAnchor(int x, int z)
        {
            CpX = x;
            CpZ = z;
            HasBase = true;
            int pad = 9;
            BuildMinX = Mathf.Max(2, x - pad);
            BuildMaxX = Mathf.Min(Width - 3, x + CpW - 1 + pad);
            BuildMinZ = Mathf.Max(2, z - pad);
            BuildMaxZ = Mathf.Min(Height - 3, z + CpH - 1 + pad);
            YardMinX = BuildMinX + 1;
            YardMaxX = BuildMaxX - 1;
            YardMinZ = BuildMinZ + 1;
            YardMaxZ = BuildMaxZ - 1;
        }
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

        public static int WaveCount(int wave)
        {
            if (wave < 0) wave = 0;
            int count = 18 + wave * 12 + (wave * wave) / 2;
            if (count > 120) count = 120;
            return count;
        }

        public static float WaveDelay(int wave)
        {
            if (wave <= 0) return 24f;
            float delay = 24f + wave * 3.5f;
            if (delay > 64f) delay = 64f;
            return delay;
        }

        public static float WaveWindow(int wave)
        {
            if (wave < 0) wave = 0;
            float window = 7f + wave * 1.15f;
            if (window > 20f) window = 20f;
            return window;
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

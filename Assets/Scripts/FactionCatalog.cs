using UnityEngine;

namespace Yonkers
{
    public enum FactionRole
    {
        Ground = 0,
        Balanced = 1,
        Air = 2
    }

    public static class FactionCatalog
    {
        public const int Count = 3;

        public static int Active()
        {
            if (GameRoot.I == null || GameRoot.I.meta == null) return 0;
            int index = GameRoot.I.meta.faction;
            if (index < 0 || index >= Count) return 0;
            return index;
        }

        public static FactionRole Role(int index)
        {
            if (index == 1) return FactionRole.Balanced;
            if (index == 2) return FactionRole.Air;
            return FactionRole.Ground;
        }

        public static string Name(int index)
        {
            if (index == 1) return "MARSHALS";
            if (index == 2) return "LANTERNS";
            return "WARDENS";
        }

        public static string RoleName(int index)
        {
            FactionRole role = Role(index);
            if (role == FactionRole.Air) return "AIR";
            if (role == FactionRole.Balanced) return "BALANCED";
            return "GROUND";
        }

        public static string Blurb(int index)
        {
            if (index == 1) return "Mid walls. Barracks and airfields.";
            if (index == 2) return "Light walls. Planes from the post and airports.";
            return "Thick walls. Barracks and an armor plant.";
        }

        public static Color Color(int index)
        {
            if (index == 1) return new Color(0.76f, 0.56f, 0.32f);
            if (index == 2) return new Color(0.82f, 0.90f, 0.96f);
            return new Color(0.36f, 0.48f, 0.24f);
        }

        public static Color Dark(int index)
        {
            if (index == 1) return new Color(0.40f, 0.28f, 0.16f);
            if (index == 2) return new Color(0.28f, 0.42f, 0.60f);
            return new Color(0.22f, 0.24f, 0.15f);
        }

        public static Color Accent(int index)
        {
            if (index == 1) return new Color(0.93f, 0.76f, 0.32f);
            if (index == 2) return new Color(1f, 0.74f, 0.26f);
            return new Color(0.82f, 0.36f, 0.12f);
        }

        public static int WallCost(int index)
        {
            if (Role(index) == FactionRole.Air) return 6;
            if (Role(index) == FactionRole.Balanced) return 8;
            return 10;
        }

        public static float WallHp(int index)
        {
            float hp = 440f;
            if (Role(index) == FactionRole.Air) hp = 150f;
            else if (Role(index) == FactionRole.Balanced) hp = 280f;
            if (GameRoot.I != null && GameRoot.I.meta != null)
                hp *= 1f + GameRoot.I.meta.engRank * 0.12f;
            if (GameRoot.I != null && (GameRoot.I.tech & 1) != 0) hp *= 1.15f;
            return hp;
        }

        public static int MaxWallTier(int index)
        {
            if (Role(index) == FactionRole.Air) return 1;
            if (Role(index) == FactionRole.Balanced) return 2;
            return 3;
        }

        public static float UpgradeHp(int index)
        {
            if (Role(index) == FactionRole.Air) return 40f;
            if (Role(index) == FactionRole.Balanced) return 90f;
            return 140f;
        }

        public static int UpgradeCost(int index)
        {
            if (Role(index) == FactionRole.Air) return 16;
            if (Role(index) == FactionRole.Balanced) return 12;
            return 10;
        }

        public static bool AllowsCannon(int index)
        {
            return Role(index) != FactionRole.Air;
        }

        public static bool Allows(int index, ProducerKind kind)
        {
            FactionRole role = Role(index);
            if (kind == ProducerKind.Barracks) return role != FactionRole.Air;
            if (kind == ProducerKind.Plant) return role == FactionRole.Ground;
            if (kind == ProducerKind.Airport) return role != FactionRole.Ground;
            return false;
        }

        public static int ProducerCap(int index, ProducerKind kind)
        {
            FactionRole role = Role(index);
            if (kind == ProducerKind.Plant) return 1;
            if (kind == ProducerKind.Barracks) return 2;
            if (kind == ProducerKind.Airport) return role == FactionRole.Air ? 3 : 2;
            return 0;
        }

        public static int ProducerCost(int index, ProducerKind kind)
        {
            if (kind == ProducerKind.Plant) return 58;
            if (kind == ProducerKind.Barracks) return Role(index) == FactionRole.Ground ? 32 : 34;
            if (kind == ProducerKind.Airport) return Role(index) == FactionRole.Air ? 46 : 42;
            return 0;
        }

        public static float ProducerHp(int index, ProducerKind kind)
        {
            if (kind == ProducerKind.Plant) return 420f;
            if (kind == ProducerKind.Barracks) return Role(index) == FactionRole.Ground ? 360f : 300f;
            return Role(index) == FactionRole.Air ? 240f : 260f;
        }

        public static string ProducerName(int index, ProducerKind kind)
        {
            if (kind == ProducerKind.Plant) return "PLANT";
            if (kind == ProducerKind.Barracks) return "BARRACKS";
            if (kind == ProducerKind.Airport) return Role(index) == FactionRole.Air ? "AIRPORT" : "AIRFIELD";
            return "PAD";
        }

        public static void TurretStats(int index, out float hp, out float range, out float damage, out float interval, out int cost)
        {
            if (Role(index) == FactionRole.Air)
            {
                hp = 180f; range = 8f; damage = 6f; interval = 0.28f; cost = 34;
                return;
            }
            if (Role(index) == FactionRole.Balanced)
            {
                hp = 240f; range = 9.5f; damage = 9f; interval = 0.2f; cost = 40;
                return;
            }
            hp = 280f; range = 10.5f; damage = 12f; interval = 0.18f; cost = 44;
        }

        public static void CannonStats(int index, out float hp, out float range, out float damage, out float interval, out int cost)
        {
            if (Role(index) == FactionRole.Ground)
            {
                hp = 340f; range = 16.5f; damage = 52f; interval = 1.15f; cost = 78;
                return;
            }
            hp = 300f; range = 15f; damage = 42f; interval = 1.1f; cost = 72;
        }

        public static bool Flies(UnitKind kind)
        {
            return kind == UnitKind.Scout || kind == UnitKind.Gunship || kind == UnitKind.Fighter || kind == UnitKind.Bomber;
        }

        public static float Fuel(UnitKind kind)
        {
            float fuel = 0f;
            if (kind == UnitKind.Gunship) fuel = 26f;
            else if (kind == UnitKind.Scout) fuel = 20f;
            else if (kind == UnitKind.Fighter) fuel = 14f;
            else if (kind == UnitKind.Bomber) fuel = 18f;
            if (fuel > 0f && GameRoot.I != null && GameRoot.I.meta != null)
                fuel *= 1f + GameRoot.I.meta.airRank * 0.12f;
            return fuel;
        }

        public static float Cruise(UnitKind kind)
        {
            if (kind == UnitKind.Gunship) return 3.2f;
            if (kind == UnitKind.Fighter) return 4.4f;
            if (kind == UnitKind.Bomber) return 3.8f;
            return 5f;
        }

        public static bool Splashes(UnitKind kind)
        {
            return kind == UnitKind.Tank || kind == UnitKind.Artillery || kind == UnitKind.Mortar || kind == UnitKind.Bomber;
        }

        public static bool UsesGunnery(UnitKind kind)
        {
            return kind == UnitKind.Rifle || kind == UnitKind.Artillery || Flies(kind);
        }

        public static bool Accepts(int index, ProducerKind producer, UnitKind kind)
        {
            FactionRole role = Role(index);
            if (producer == ProducerKind.Barracks && role == FactionRole.Ground)
                return kind == UnitKind.Rifle || kind == UnitKind.Mortar;
            if (producer == ProducerKind.Barracks && role == FactionRole.Balanced)
                return kind == UnitKind.Rifle || kind == UnitKind.Engineer;
            if (producer == ProducerKind.Airport && role == FactionRole.Air)
                return kind == UnitKind.Scout || kind == UnitKind.Gunship || kind == UnitKind.Bomber;
            if (producer == ProducerKind.Airport && role == FactionRole.Balanced)
                return kind == UnitKind.Fighter;
            return false;
        }

        public static void UnitStats(int index, UnitKind kind, out float hp, out float range, out float damage, out float interval, out int cost, out float speed, out float leash, out float train, out int cap)
        {
            hp = 90f; range = 8f; damage = 10f; interval = 0.4f; cost = 20; speed = 3f; leash = 12f; train = 5f; cap = 8;
            FactionRole role = Role(index);
            if (kind == UnitKind.Rifle && role == FactionRole.Ground)
            {
                hp = 155f; range = 8.2f; damage = 15f; interval = 0.3f; cost = 16; speed = 3.05f; leash = 12f; train = 4.2f; cap = 16;
            }
            else if (kind == UnitKind.Rifle)
            {
                hp = 110f; range = 8.5f; damage = 12f; interval = 0.36f; cost = 16; speed = 3.3f; leash = 13f; train = 4.8f; cap = 14;
            }
            else if (kind == UnitKind.Tank)
            {
                hp = 580f; range = 11f; damage = 44f; interval = 1.05f; cost = 40; speed = 1.95f; leash = 15f; train = 6.5f; cap = 4;
            }
            else if (kind == UnitKind.Artillery)
            {
                hp = 250f; range = 16f; damage = 32f; interval = 1.35f; cost = 36; speed = 1.6f; leash = 14f; train = 7f; cap = 3;
            }
            else if (kind == UnitKind.Scout)
            {
                hp = 84f; range = 13f; damage = 11f; interval = 0.22f; cost = 11; speed = 7.4f; leash = 28f; train = 3f; cap = 8;
            }
            else if (kind == UnitKind.Gunship)
            {
                hp = 230f; range = 12.5f; damage = 28f; interval = 0.45f; cost = 22; speed = 5.3f; leash = 24f; train = 5.6f; cap = 4;
            }
            else if (kind == UnitKind.Fighter)
            {
                hp = 110f; range = 11f; damage = 12f; interval = 0.3f; cost = 15; speed = 6.3f; leash = 20f; train = 4.8f; cap = 6;
            }
            else if (kind == UnitKind.Engineer)
            {
                hp = 120f; range = 4.2f; damage = 0f; interval = 0.4f; cost = 18; speed = 2.8f; leash = 14f; train = 4.2f; cap = 6;
            }
            else if (kind == UnitKind.Mortar)
            {
                hp = 90f; range = 16f; damage = 18f; interval = 1.4f; cost = 26; speed = 2.1f; leash = 12f; train = 5.4f; cap = 4;
            }
            else if (kind == UnitKind.Bomber)
            {
                hp = 160f; range = 9f; damage = 34f; interval = 0.85f; cost = 30; speed = 4.6f; leash = 20f; train = 6.2f; cap = 3;
            }
            if (GameRoot.I != null && (GameRoot.I.tech & 4) != 0 && Flies(kind)) cap += 1;
        }

        public static int Cost(int index, UnitKind kind)
        {
            float hp, range, damage, interval, speed, leash, train;
            int cost, cap;
            UnitStats(index, kind, out hp, out range, out damage, out interval, out cost, out speed, out leash, out train, out cap);
            return cost;
        }

        public static int Cap(int index, UnitKind kind)
        {
            float hp, range, damage, interval, speed, leash, train;
            int cost, cap;
            UnitStats(index, kind, out hp, out range, out damage, out interval, out cost, out speed, out leash, out train, out cap);
            return cap;
        }

        public static float TrainTime(int index, UnitKind kind)
        {
            float hp, range, damage, interval, speed, leash, train;
            int cost, cap;
            UnitStats(index, kind, out hp, out range, out damage, out interval, out cost, out speed, out leash, out train, out cap);
            return train * TrainMul();
        }

        public static float TrainMul()
        {
            float mul = 1f;
            if (GameRoot.I != null && GameRoot.I.meta != null)
                mul -= GameRoot.I.meta.logisticsRank * 0.08f;
            if (GameRoot.I != null && (GameRoot.I.tech & 8) != 0) mul -= 0.12f;
            if (mul < 0.55f) mul = 0.55f;
            return mul;
        }

        public static string UnitName(UnitKind kind)
        {
            if (kind == UnitKind.Scout) return "SCOUT";
            if (kind == UnitKind.Gunship) return "GUNSHIP";
            if (kind == UnitKind.Fighter) return "FIGHTER";
            if (kind == UnitKind.Engineer) return "ENGINEER";
            if (kind == UnitKind.Mortar) return "MORTAR";
            if (kind == UnitKind.Bomber) return "BOMBER";
            if (kind == UnitKind.Artillery) return "GUN";
            if (kind == UnitKind.Tank) return "TANK";
            if (kind == UnitKind.Rifle) return "RIFLE";
            return "UNIT";
        }
    }
}

using UnityEngine;

namespace Yonkers
{
    public class GridBoard
    {
        public bool[] staticBlocked;
        public bool[] blocked;

        public int CellCount { get { return GameConfig.Width * GameConfig.Height; } }

        public void Init()
        {
            int n = CellCount;
            staticBlocked = new bool[n];
            blocked = new bool[n];
            for (int z = 0; z < GameConfig.Height; z++)
            {
                for (int x = 0; x < GameConfig.Width; x++)
                {
                    if (!GameConfig.IsStreet(x, z)) BlockStatic(x, z);
                }
            }
        }

        public int Index(int x, int z) { return z * GameConfig.Width + x; }

        public bool InBounds(int x, int z)
        {
            return x >= 0 && z >= 0 && x < GameConfig.Width && z < GameConfig.Height;
        }

        public bool BlockedOrOut(int x, int z)
        {
            return !InBounds(x, z) || blocked[Index(x, z)];
        }

        public bool WalkableCell(int x, int z)
        {
            return InBounds(x, z) && !blocked[Index(x, z)];
        }

        public void BlockStatic(int x, int z)
        {
            if (!InBounds(x, z)) return;
            int i = Index(x, z);
            staticBlocked[i] = true;
            blocked[i] = true;
        }

        public void CopyStatic()
        {
            System.Array.Copy(staticBlocked, blocked, blocked.Length);
        }

        public Vector3 Center(int x, int z)
        {
            return new Vector3((x + 0.5f) * GameConfig.Cell, 0f, (z + 0.5f) * GameConfig.Cell);
        }

        public bool WorldToCell(Vector3 p, out int x, out int z)
        {
            x = Mathf.FloorToInt(p.x / GameConfig.Cell);
            z = Mathf.FloorToInt(p.z / GameConfig.Cell);
            return InBounds(x, z);
        }

        public bool InBuildZone(int x, int z)
        {
            if (x < GameConfig.StreetMinX || x > GameConfig.StreetMaxX) return false;
            if (z < GameConfig.BuildMinZ || z > GameConfig.BuildMaxZ) return false;
            if (x >= GameConfig.CpX && x < GameConfig.CpX + GameConfig.CpW &&
                z >= GameConfig.CpZ && z < GameConfig.CpZ + GameConfig.CpH) return false;
            return true;
        }
    }
}

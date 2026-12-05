using UnityEngine;

namespace Yonkers
{
    public class GridBoard
    {
        public const byte SurfaceGrass = 0;
        public const byte SurfaceWater = 1;
        public const byte SurfaceDirt = 2;
        public const byte SurfaceCrop = 3;
        public const byte SurfaceDitch = 4;

        public bool[] staticBlocked;
        public bool[] blocked;
        public byte[] height;
        public byte[] surface;
        // Reserved for a later under-layer. 0 means no tunnel. Shallow water is not deep enough to dig.
        public byte[] tunnel;
        public byte[] trap;

        public int CellCount { get { return GameConfig.Width * GameConfig.Height; } }

        public void Init()
        {
            int n = CellCount;
            staticBlocked = new bool[n];
            blocked = new bool[n];
            height = new byte[n];
            surface = new byte[n];
            tunnel = new byte[n];
            trap = new byte[n];
            for (int i = 0; i < n; i++) height[i] = 1;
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

        public void ClearBlocks()
        {
            if (staticBlocked == null) return;
            for (int i = 0; i < staticBlocked.Length; i++)
            {
                staticBlocked[i] = false;
                blocked[i] = false;
            }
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
            if (!GameConfig.HasBase) return false;
            if (x < 2 || z < 2 || x >= GameConfig.Width - 2 || z >= GameConfig.Height - 2) return false;
            if (IsCommand(x, z) || IsWater(x, z)) return false;
            if (staticBlocked != null && staticBlocked[Index(x, z)]) return false;
            return true;
        }

        public bool IsWater(int x, int z)
        {
            return InBounds(x, z) && surface != null && surface[Index(x, z)] == SurfaceWater;
        }

        public bool IsCommand(int x, int z)
        {
            return x >= GameConfig.CpX && x < GameConfig.CpX + GameConfig.CpW &&
                   z >= GameConfig.CpZ && z < GameConfig.CpZ + GameConfig.CpH;
        }

        public int CellHeight(int x, int z)
        {
            if (!InBounds(x, z) || height == null) return 1;
            if (IsWater(x, z)) return 0;
            return height[Index(x, z)];
        }

        public float SurfaceY(int x, int z)
        {
            if (!InBounds(x, z) || height == null) return 0f;
            if (IsWater(x, z)) return 0.16f;
            return height[Index(x, z)] * GameConfig.HeightStep;
        }

        public bool CanStep(int x, int z, int nx, int nz)
        {
            if (!WalkableCell(nx, nz)) return false;
            if (!InBounds(x, z)) return true;
            int dh = CellHeight(nx, nz) - CellHeight(x, z);
            if (dh < 0) dh = -dh;
            return dh <= 1;
        }

        public bool Raise(int x, int z)
        {
            if (!InBounds(x, z) || IsCommand(x, z) || height == null) return false;
            int i = Index(x, z);
            if (surface[i] == SurfaceWater)
            {
                surface[i] = SurfaceDirt;
                height[i] = 1;
                return true;
            }
            if (height[i] >= GameConfig.MaxHeight) return false;
            height[i]++;
            return true;
        }

        public bool Lower(int x, int z)
        {
            if (!InBounds(x, z) || IsCommand(x, z) || height == null) return false;
            int i = Index(x, z);
            if (surface[i] == SurfaceWater) return false;
            if (height[i] <= 0) return false;
            height[i]--;
            return true;
        }

        public bool ClearCell(int x, int z)
        {
            if (!InBounds(x, z) || IsCommand(x, z) || height == null) return false;
            int i = Index(x, z);
            surface[i] = SurfaceDirt;
            height[i] = 1;
            return true;
        }

        public bool Ditch(int x, int z)
        {
            if (!InBounds(x, z) || IsCommand(x, z) || IsWater(x, z) || height == null) return false;
            int i = Index(x, z);
            if (height[i] > 0) height[i]--;
            surface[i] = SurfaceDitch;
            return true;
        }
    }
}

namespace Yonkers
{
    public static class MapGenerator
    {
        public static void Generate(GridBoard board, MapPreset preset, int seed)
        {
            if (seed == 0) seed = 1;
            int w = GameConfig.Width;
            int h = GameConfig.Height;
            for (int z = 0; z < h; z++)
            {
                for (int x = 0; x < w; x++)
                {
                    int i = board.Index(x, z);
                    float n = Noise(x, z, seed);
                    int height = 1;
                    byte surface = GridBoard.SurfaceGrass;
                    bool yard = InYard(x, z);
                    bool rim = x < 2 || z < 2 || x > w - 3 || z > h - 3;

                    if (preset == MapPreset.Farmland)
                    {
                        if (InRoad(x, z) || yard) surface = GridBoard.SurfaceDirt;
                        else if (InField(x, z)) surface = GridBoard.SurfaceCrop;
                        if (!yard && !rim && !InRoad(x, z) && !InField(x, z) && n > 0.8f) height = 2;
                    }
                    else if (preset == MapPreset.Hills)
                    {
                        height = 1;
                        if (n > 0.42f) height = 2;
                        if (n > 0.74f) height = 3;
                        if (yard) height = 1;
                        if (rim) height = 1;
                    }
                    else if (preset == MapPreset.Swamp)
                    {
                        bool pad = NearPost(x, z) <= 6;
                        if (!rim && !pad && n < 0.46f)
                        {
                            surface = GridBoard.SurfaceWater;
                            height = 0;
                        }
                        else if (yard) surface = GridBoard.SurfaceDirt;
                    }
                    else
                    {
                        if (yard || InRoad(x, z)) surface = GridBoard.SurfaceDirt;
                        if (OnRidge(x, z) && !InCorridor(x, z)) height = 3;
                        if (rim) height = 1;
                    }

                    board.height[i] = (byte)height;
                    board.surface[i] = surface;
                    board.tunnel[i] = 0;
                }
            }

            if (preset == MapPreset.Hills) EaseCliffs(board);
        }

        static void EaseCliffs(GridBoard board)
        {
            Clamp(board);
            PinYardAndRim(board);
            Clamp(board);
        }

        static void Clamp(GridBoard board)
        {
            int w = GameConfig.Width;
            int h = GameConfig.Height;
            var copy = new byte[board.height.Length];
            for (int pass = 0; pass < 8; pass++)
            {
                System.Array.Copy(board.height, copy, copy.Length);
                for (int z = 0; z < h; z++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        int i = board.Index(x, z);
                        int height = copy[i];
                        TryLower(copy, x + 1, z, ref height);
                        TryLower(copy, x - 1, z, ref height);
                        TryLower(copy, x, z + 1, ref height);
                        TryLower(copy, x, z - 1, ref height);
                        board.height[i] = (byte)height;
                    }
                }
            }
        }

        static void PinYardAndRim(GridBoard board)
        {
            int w = GameConfig.Width;
            int h = GameConfig.Height;
            for (int z = GameConfig.BuildMinZ; z <= GameConfig.BuildMaxZ; z++)
            {
                for (int x = GameConfig.BuildMinX; x <= GameConfig.BuildMaxX; x++)
                    board.height[board.Index(x, z)] = 1;
            }
            for (int z = 0; z < h; z++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (x < 2 || z < 2 || x > w - 3 || z > h - 3)
                        board.height[board.Index(x, z)] = 1;
                }
            }
        }

        static void TryLower(byte[] copy, int x, int z, ref int height)
        {
            if (x < 0 || z < 0 || x >= GameConfig.Width || z >= GameConfig.Height) return;
            int n = copy[z * GameConfig.Width + x];
            if (height > n + 1) height = n + 1;
        }

        public static bool InYard(int x, int z)
        {
            return x >= GameConfig.BuildMinX && x <= GameConfig.BuildMaxX &&
                   z >= GameConfig.BuildMinZ && z <= GameConfig.BuildMaxZ;
        }

        public static bool InField(int x, int z)
        {
            bool west = x >= 1 && x <= 15;
            bool east = x >= 20 && x <= 34;
            bool south = z >= 1 && z <= 13;
            bool north = z >= 30 && z <= 42;
            return (west || east) && (south || north);
        }

        public static bool InRoad(int x, int z)
        {
            bool ns = x >= 16 && x <= 19 && (z <= 13 || z >= 30);
            bool ew = z >= 20 && z <= 23 && (x <= 9 || x >= 26);
            return ns || ew;
        }

        public static int NearPost(int x, int z)
        {
            int cx = GameConfig.CpX + 1;
            int cz = GameConfig.CpZ + 1;
            int dx = x - cx;
            int dz = z - cz;
            if (dx < 0) dx = -dx;
            if (dz < 0) dz = -dz;
            return dx > dz ? dx : dz;
        }

        static bool OnRidge(int x, int z)
        {
            int d = NearPost(x, z);
            return d >= 8 && d <= 10;
        }

        static bool InCorridor(int x, int z)
        {
            int cx = GameConfig.CpX + 1;
            int cz = GameConfig.CpZ + 1;
            int dx = x - cx;
            int dz = z - cz;
            if (dx < 0) dx = -dx;
            if (dz < 0) dz = -dz;
            return dx <= 1 || dz <= 1;
        }

        static float Noise(int x, int z, int seed)
        {
            int ix = x >> 2;
            int iz = z >> 2;
            float fx = (x & 3) / 4f;
            float fz = (z & 3) / 4f;
            float a = Hash01(ix, iz, seed);
            float b = Hash01(ix + 1, iz, seed);
            float c = Hash01(ix, iz + 1, seed);
            float d = Hash01(ix + 1, iz + 1, seed);
            float ab = a + (b - a) * fx;
            float cd = c + (d - c) * fx;
            return ab + (cd - ab) * fz;
        }

        static float Hash01(int x, int z, int seed)
        {
            int n = x * 374761393 + z * 668265263 + seed * 1442695041;
            n = (n ^ (n >> 13)) * 1274126177;
            return (n & 255) / 255f;
        }
    }
}

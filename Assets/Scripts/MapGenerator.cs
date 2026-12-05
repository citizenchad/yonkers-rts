namespace Yonkers
{
    public static class MapGenerator
    {
        public static void Generate(GridBoard board, MapPreset preset, int seed)
        {
            Fill(board, preset, seed);
            Stamp(board, preset);
        }

        public static bool CanHost(GridBoard board, int x, int z)
        {
            if (board == null) return false;
            if (x < 3 || z < 3 || x + GameConfig.CpW >= GameConfig.Width - 2 || z + GameConfig.CpH >= GameConfig.Height - 2) return false;
            for (int dz = 0; dz < GameConfig.CpH; dz++)
                for (int dx = 0; dx < GameConfig.CpW; dx++)
                    if (!board.InBounds(x + dx, z + dz) || board.IsWater(x + dx, z + dz)) return false;
            return true;
        }

        public static void FlattenPad(GridBoard board, int x, int z)
        {
            if (board == null) return;
            for (int dz = -5; dz <= GameConfig.CpH + 4; dz++)
            {
                for (int dx = -5; dx <= GameConfig.CpW + 4; dx++)
                {
                    int cx = x + dx;
                    int cz = z + dz;
                    if (!board.InBounds(cx, cz)) continue;
                    int i = board.Index(cx, cz);
                    board.height[i] = 1;
                    board.surface[i] = GridBoard.SurfaceDirt;
                    board.staticBlocked[i] = false;
                    board.blocked[i] = false;
                }
            }
        }

        public static void CenterOn(GridBoard board, int x, int z, MapPreset preset)
        {
            int tx = GameConfig.CpX + GameConfig.CpW / 2;
            int tz = GameConfig.CpZ + GameConfig.CpH / 2;
            Shift(board, tx - x, tz - z);
            Stamp(board, preset);
        }

        static void Fill(GridBoard board, MapPreset preset, int seed)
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
                    if (preset == MapPreset.Farmland)
                    {
                        if (n > 0.4f) height = 2;
                        if (n > 0.78f) height = 3;
                    }
                    else if (preset == MapPreset.Hills)
                    {
                        if (n > 0.28f) height = 2;
                        if (n > 0.55f) height = 3;
                        if (n > 0.8f) height = 4;
                    }
                    else if (preset == MapPreset.Swamp)
                    {
                        if (n < 0.58f)
                        {
                            surface = GridBoard.SurfaceWater;
                            height = 0;
                        }
                    }
                    else
                    {
                        height = 1;
                        if (n > 0.72f) height = 2;
                    }
                    board.height[i] = (byte)height;
                    board.surface[i] = surface;
                    board.tunnel[i] = 0;
                }
            }
        }

        static void Stamp(GridBoard board, MapPreset preset)
        {
            int w = GameConfig.Width;
            int h = GameConfig.Height;
            for (int z = 0; z < h; z++)
            {
                for (int x = 0; x < w; x++)
                {
                    int i = board.Index(x, z);
                    bool rim = x < 2 || z < 2 || x > w - 3 || z > h - 3;
                    if (rim)
                    {
                        board.surface[i] = GridBoard.SurfaceGrass;
                        if (board.height[i] < 1) board.height[i] = 1;
                    }
                    if (preset == MapPreset.Farmland)
                    {
                        if (InYard(x, z) || InRoad(x, z))
                        {
                            board.surface[i] = GridBoard.SurfaceDirt;
                            board.height[i] = 1;
                        }
                        else if (InField(x, z))
                            board.surface[i] = GridBoard.SurfaceCrop;
                    }
                    else if (preset == MapPreset.Swamp)
                    {
                        if (rim || NearPost(x, z) <= 8)
                        {
                            board.surface[i] = InYard(x, z) ? GridBoard.SurfaceDirt : GridBoard.SurfaceGrass;
                            board.height[i] = 1;
                        }
                    }
                    else if (preset == MapPreset.Bottleneck)
                    {
                        if (InYard(x, z) || InCorridor(x, z) || rim)
                        {
                            board.height[i] = 1;
                            board.surface[i] = InYard(x, z) ? GridBoard.SurfaceDirt : GridBoard.SurfaceGrass;
                        }
                        else if (OnRidge(x, z))
                        {
                            board.height[i] = 4;
                            board.surface[i] = GridBoard.SurfaceGrass;
                        }
                    }
                    else if (InYard(x, z))
                    {
                        board.height[i] = 1;
                        board.surface[i] = GridBoard.SurfaceDirt;
                    }
                }
            }
            if (preset == MapPreset.Hills) EaseCliffs(board);
            else if (preset != MapPreset.Bottleneck) Clamp(board);
        }

        static void Shift(GridBoard board, int dx, int dz)
        {
            int w = GameConfig.Width;
            int h = GameConfig.Height;
            var heights = (byte[])board.height.Clone();
            var surfaces = (byte[])board.surface.Clone();
            for (int z = 0; z < h; z++)
            {
                for (int x = 0; x < w; x++)
                {
                    int sx = x - dx;
                    int sz = z - dz;
                    sx %= w;
                    sz %= h;
                    if (sx < 0) sx += w;
                    if (sz < 0) sz += h;
                    int i = board.Index(x, z);
                    board.height[i] = heights[sz * w + sx];
                    board.surface[i] = surfaces[sz * w + sx];
                    board.tunnel[i] = 0;
                }
            }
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
            return x >= GameConfig.WorldMinX && x <= GameConfig.WorldMaxX &&
                   z >= GameConfig.WorldMinZ && z <= GameConfig.WorldMaxZ;
        }

        public static bool InField(int x, int z)
        {
            int cx = GameConfig.WorldX + 1;
            int cz = GameConfig.WorldZ + 1;
            bool west = x >= 2 && x <= cx - 6;
            bool east = x >= cx + 6 && x <= GameConfig.Width - 3;
            bool south = z >= 2 && z <= cz - 6;
            bool north = z >= cz + 6 && z <= GameConfig.Height - 3;
            return (west || east) && (south || north);
        }

        public static bool InRoad(int x, int z)
        {
            int cx = GameConfig.WorldX;
            int cz = GameConfig.WorldZ;
            bool ns = x >= cx && x < cx + 3 && z > 1 && z < GameConfig.Height - 2;
            bool ew = z >= cz && z < cz + 3 && x > 1 && x < GameConfig.Width - 2;
            return (ns || ew) && !InYard(x, z);
        }

        public static int NearPost(int x, int z)
        {
            int cx = GameConfig.WorldX + 1;
            int cz = GameConfig.WorldZ + 1;
            int dx = x - cx;
            int dz = z - cz;
            if (dx < 0) dx = -dx;
            if (dz < 0) dz = -dz;
            return dx > dz ? dx : dz;
        }

        static bool OnRidge(int x, int z)
        {
            int d = NearPost(x, z);
            return d >= 16 && d <= 19;
        }

        static bool InCorridor(int x, int z)
        {
            int cx = GameConfig.WorldX + 1;
            int cz = GameConfig.WorldZ + 1;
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

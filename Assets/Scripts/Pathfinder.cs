using UnityEngine;

namespace Yonkers
{
    // Grid A* for player units. The horde keeps the flow field.
    // Searches are throttled by Army so a large roster does not all repath in one frame.
    public static class Pathfinder
    {
        static readonly int[] score = new int[GameConfig.Width * GameConfig.Height];
        static readonly int[] prev = new int[GameConfig.Width * GameConfig.Height];
        static readonly int[] open = new int[GameConfig.Width * GameConfig.Height];
        static readonly int[] seen = new int[GameConfig.Width * GameConfig.Height];
        static int stamp;

        public static int Search(GridBoard board, int x0, int z0, int x1, int z1, int[] path, int cap)
        {
            if (board == null || path == null || cap <= 0) return 0;
            if (!board.InBounds(x0, z0) || !board.InBounds(x1, z1)) return 0;
            stamp++;
            if (stamp == int.MaxValue)
            {
                stamp = 1;
                System.Array.Clear(seen, 0, seen.Length);
            }
            int start = board.Index(x0, z0);
            int goal = board.Index(x1, z1);
            int count = 0;
            open[count++] = start;
            seen[start] = stamp;
            score[start] = 0;
            prev[start] = -1;
            int found = -1;
            int guard = 0;
            while (count > 0 && guard++ < 5000)
            {
                int best = 0;
                int bestF = int.MaxValue;
                for (int i = 0; i < count; i++)
                {
                    int cell = open[i];
                    int cx = cell % GameConfig.Width;
                    int cz = cell / GameConfig.Width;
                    int f = score[cell] + (Mathf.Abs(cx - x1) + Mathf.Abs(cz - z1)) * 2;
                    if (f < bestF)
                    {
                        bestF = f;
                        best = i;
                    }
                }
                int cur = open[best];
                open[best] = open[--count];
                if (cur == goal)
                {
                    found = cur;
                    break;
                }
                int x = cur % GameConfig.Width;
                int z = cur / GameConfig.Width;
                for (int dz = -1; dz <= 1; dz++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int nx = x + dx;
                        int nz = z + dz;
                        if (!board.CanStep(x, z, nx, nz)) continue;
                        if (dx != 0 && dz != 0)
                        {
                            if (board.BlockedOrOut(x + dx, z) || board.BlockedOrOut(x, z + dz)) continue;
                        }
                        int ni = board.Index(nx, nz);
                        int step = (dx != 0 && dz != 0) ? 3 : 2;
                        int next = score[cur] + step;
                        if (seen[ni] == stamp && next >= score[ni]) continue;
                        seen[ni] = stamp;
                        score[ni] = next;
                        prev[ni] = cur;
                        open[count++] = ni;
                    }
                }
            }
            if (found < 0) return 0;
            int len = 0;
            int walk = found;
            int safety = 0;
            while (walk >= 0 && len < cap && safety++ < cap + 2)
            {
                path[len++] = walk;
                if (walk == start) break;
                walk = prev[walk];
            }
            for (int i = 0; i < len / 2; i++)
            {
                int tmp = path[i];
                path[i] = path[len - 1 - i];
                path[len - 1 - i] = tmp;
            }
            return len;
        }
    }
}

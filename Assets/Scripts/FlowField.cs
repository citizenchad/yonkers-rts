using System.Collections.Generic;
using UnityEngine;

namespace Yonkers
{
    public class FlowField
    {
        public Vector2[] dir;
        int[] dist;
        bool[] done;
        readonly List<int> heapD = new List<int>(512);
        readonly List<int> heapI = new List<int>(512);

        public void Rebuild(GridBoard board, int goalX, int goalZ, int goalW, int goalH)
        {
            int n = board.CellCount;
            if (dist == null || dist.Length != n)
            {
                dist = new int[n];
                dir = new Vector2[n];
                done = new bool[n];
            }

            for (int i = 0; i < n; i++)
            {
                dist[i] = int.MaxValue;
                dir[i] = Vector2.zero;
                done[i] = false;
            }

            heapD.Clear();
            heapI.Clear();
            for (int z = goalZ; z < goalZ + goalH; z++)
            {
                for (int x = goalX; x < goalX + goalW; x++)
                {
                    if (!board.InBounds(x, z)) continue;
                    int i = board.Index(x, z);
                    dist[i] = 0;
                    Push(0, i);
                }
            }

            int guard = 0;
            int limit = n * 16;
            while (heapD.Count > 0 && guard++ < limit)
            {
                int d;
                int u;
                Pop(out d, out u);
                if (d != dist[u] || done[u]) continue;
                done[u] = true;
                int ux = u % GameConfig.Width;
                int uz = u / GameConfig.Width;
                for (int dz = -1; dz <= 1; dz++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int nx = ux + dx;
                        int nz = uz + dz;
                        if (!board.InBounds(nx, nz)) continue;
                        int ni = board.Index(nx, nz);
                        if (board.blocked[ni] && dist[ni] != 0) continue;
                    int dh = board.CellHeight(ux, uz) - board.CellHeight(nx, nz);
                    if (dh < 0) dh = -dh;
                    if (dh > 1) continue;
                        if (dx != 0 && dz != 0)
                        {
                            if (board.BlockedOrOut(ux + dx, uz) || board.BlockedOrOut(ux, uz + dz))
                                continue;
                        }
                        int step = (dx != 0 && dz != 0) ? 3 : 2;
                        int nd = dist[u] + step;
                        if (nd < dist[ni])
                        {
                            dist[ni] = nd;
                            Push(nd, ni);
                        }
                    }
                }
            }

            float gx = goalX + goalW * 0.5f;
            float gz = goalZ + goalH * 0.5f;
            for (int z = 0; z < GameConfig.Height; z++)
            {
                for (int x = 0; x < GameConfig.Width; x++)
                {
                    int i = board.Index(x, z);
                    int best = dist[i];
                    int bx = x;
                    int bz = z;
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if (dx == 0 && dz == 0) continue;
                            int nx = x + dx;
                            int nz = z + dz;
                            if (!board.InBounds(nx, nz)) continue;
                            int ni = board.Index(nx, nz);
                            if (dist[ni] < best)
                            {
                                best = dist[ni];
                                bx = nx;
                                bz = nz;
                            }
                        }
                    }
                    if (bx != x || bz != z)
                    {
                        float mx = bx - x;
                        float mz = bz - z;
                        float mag = Mathf.Sqrt(mx * mx + mz * mz);
                        dir[i] = new Vector2(mx / mag, mz / mag);
                    }
                    else if (dist[i] == int.MaxValue)
                    {
                        float mx = gx - (x + 0.5f);
                        float mz = gz - (z + 0.5f);
                        float mag = Mathf.Sqrt(mx * mx + mz * mz);
                        if (mag > 0.001f) dir[i] = new Vector2(mx / mag, mz / mag);
                    }
                }
            }
        }

        public Vector3 Sample(GridBoard board, int x, int z)
        {
            if (dir == null || !board.InBounds(x, z)) return new Vector3(0f, 0f, -1f);
            Vector2 d = dir[board.Index(x, z)];
            if (d.sqrMagnitude < 0.0001f) return Vector3.zero;
            return new Vector3(d.x, 0f, d.y);
        }

        void Push(int d, int node)
        {
            heapD.Add(d);
            heapI.Add(node);
            int i = heapD.Count - 1;
            while (i > 0)
            {
                int p = (i - 1) >> 1;
                if (heapD[p] <= heapD[i]) break;
                Swap(p, i);
                i = p;
            }
        }

        void Pop(out int d, out int node)
        {
            d = heapD[0];
            node = heapI[0];
            int last = heapD.Count - 1;
            heapD[0] = heapD[last];
            heapI[0] = heapI[last];
            heapD.RemoveAt(last);
            heapI.RemoveAt(last);
            int i = 0;
            while (true)
            {
                int l = i * 2 + 1;
                if (l >= heapD.Count) break;
                int r = l + 1;
                int s = l;
                if (r < heapD.Count && heapD[r] < heapD[l]) s = r;
                if (heapD[i] <= heapD[s]) break;
                Swap(i, s);
                i = s;
            }
        }

        void Swap(int a, int b)
        {
            int td = heapD[a];
            heapD[a] = heapD[b];
            heapD[b] = td;
            int ti = heapI[a];
            heapI[a] = heapI[b];
            heapI[b] = ti;
        }
    }
}

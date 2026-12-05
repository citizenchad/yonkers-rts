using System.Collections.Generic;
using UnityEngine;

namespace Yonkers
{
    public class CityVisuals : MonoBehaviour
    {
        readonly System.Collections.Generic.List<Burnable> trees = new System.Collections.Generic.List<Burnable>();
        public int deadTrees;
        public int spreadCount;
        public int litByWeapon;
        const int MaxBurning = 12;
        const float SpreadReach = 9f;
        const float BurnRadius = 10f;

        static readonly int[] Trees =
        {
            3, 8, 7, 5, 5, 12, 8, 32, 4, 37, 9, 40,
            28, 6, 32, 10, 33, 31, 27, 37, 31, 41,
            14, 5, 22, 8, 14, 38, 23, 40
        };

        public void Build(GridBoard board)
        {
            Build(board, MapPreset.Farmland);
        }

        public void Build(GridBoard board, MapPreset preset)
        {
            trees.Clear();
            deadTrees = 0;
            spreadCount = 0;
            litByWeapon = 0;
            Transform old = transform.Find("Farm");
            if (old != null) Destroy(old.gameObject);

            var root = new GameObject("Farm");
            root.transform.SetParent(transform, false);

            var wood = ProcMesh.MakeLit(new Color(0.34f, 0.24f, 0.14f), 0.02f, 0.12f);
            var barn = ProcMesh.MakeLit(new Color(0.48f, 0.16f, 0.12f), 0.04f, 0.16f);
            var canopy = ProcMesh.MakeLit(new Color(0.18f, 0.28f, 0.12f), 0.02f, 0.08f);
            var wheat = ProcMesh.MakeLit(new Color(0.72f, 0.62f, 0.22f), 0.02f, 0.1f);
            var hay = ProcMesh.MakeLit(new Color(0.62f, 0.48f, 0.18f), 0.02f, 0.1f);
            var trunk = ProcMesh.MakeLit(new Color(0.28f, 0.18f, 0.1f), 0.05f, 0.1f);

            if (preset == MapPreset.Farmland)
            {
                int cx = GameConfig.WorldX + 1;
                int cz = GameConfig.WorldZ + 1;
                Field(board, root.transform, wheat, 2f, cx - 6f, 2f, cz - 6f, 11);
                Field(board, root.transform, wheat, cx + 6f, GameConfig.Width - 3f, 2f, cz - 6f, 17);
                Field(board, root.transform, wheat, 2f, cx - 6f, cz + 6f, GameConfig.Height - 3f, 23);
                Field(board, root.transform, wheat, cx + 6f, GameConfig.Width - 3f, cz + 6f, GameConfig.Height - 3f, 29);

                var posts = new List<ProcMesh.Stamp>();
                var rails = new List<ProcMesh.Stamp>();
                int x0 = GameConfig.WorldMinX - 1;
                int x1 = GameConfig.WorldMaxX + 1;
                int z0 = GameConfig.WorldMinZ - 1;
                int z1 = GameConfig.WorldMaxZ + 1;
                FenceRow(board, posts, rails, true, z0, x0, x1);
                FenceRow(board, posts, rails, true, z1, x0, x1);
                FenceRow(board, posts, rails, false, x0, z0, z1);
                FenceRow(board, posts, rails, false, x1, z0, z1);
                DropBake(root.transform, "FencePosts", wood, posts);
                DropBake(root.transform, "FenceRails", wood, rails);

                for (int i = 0; i < Trees.Length; i += 2)
                    Plant(board, root.transform, canopy, trunk, Trees[i], Trees[i + 1]);

                Hay(board, root.transform, hay, 8, 12);
                Hay(board, root.transform, hay, GameConfig.Width - 8, 10);
                Hay(board, root.transform, hay, 7, GameConfig.Height - 10);
                Hay(board, root.transform, hay, GameConfig.Width - 9, GameConfig.Height - 9);
                Barn(board, root.transform, barn, wood, 3, 4);
                Silo(board, root.transform, wood, GameConfig.Width - 6, GameConfig.Height - 6);
                Shed(board, root.transform, wood, barn, GameConfig.Width - 7, 4);
                YardLight(root.transform, Sit(board, x0, z0, x0 + 0.2f, z0 + 0.2f));
                YardLight(root.transform, Sit(board, x1, z1, x1 - 0.2f, z1 - 0.2f));
                Smoke(root.transform, Sit(board, 5, 6, 5.2f, 6.4f) + Vector3.up * 3.2f);
                Smoke(root.transform, new Vector3(GameConfig.Width - 5f, board.SurfaceY(GameConfig.Width - 6, GameConfig.Height - 6) + 4.5f, GameConfig.Height - 5f));
            }
            ScatterTrees(board, preset, root.transform, canopy, trunk);
            Dress(board, preset, root.transform);

            if (GameConfig.HasBase)
            {
                Shader zoneShader = Shader.Find("Legacy Shaders/Transparent/Diffuse");
                Material zoneMat = zoneShader != null
                    ? new Material(zoneShader)
                    : ProcMesh.MakeLit(new Color(0.45f, 0.4f, 0.2f, 0.12f), 0f, 0f);
                zoneMat.color = new Color(0.95f, 0.72f, 0.28f, 0.16f);
                float zw = 6f;
                float zd = 6f;
                int zx = GameConfig.CpX;
                int zz = GameConfig.CpZ;
                Quad(root.transform, "BuildZone", zoneMat,
                    new Vector3(GameConfig.CpX + 1f, board.SurfaceY(zx, zz) + 0.08f, GameConfig.CpZ + 1f),
                    new Vector3(zw, 1f, zd));
            }
        }

        public static bool StartsFire(UnitKind kind)
        {
            return kind == UnitKind.Gunship || kind == UnitKind.Artillery || kind == UnitKind.Bomber || kind == UnitKind.Mortar;
        }

        public static void TryScorch(Vector3 pos, UnitKind kind)
        {
            if (!StartsFire(kind) || GameRoot.I == null || GameRoot.I.city == null) return;
            GameRoot.I.city.Ignite(pos, 3f);
        }

        public static void TryScorch(Vector3 pos, bool hot)
        {
            if (!hot || GameRoot.I == null || GameRoot.I.city == null) return;
            GameRoot.I.city.Ignite(pos, 3f);
        }

        public int TreeCount()
        {
            int n = 0;
            for (int i = 0; i < trees.Count; i++)
                if (trees[i] != null && !trees[i].dead) n++;
            return n;
        }

        public int BurningCount()
        {
            int n = 0;
            for (int i = 0; i < trees.Count; i++)
                if (trees[i] != null && trees[i].burning && !trees[i].dead) n++;
            return n;
        }

        public Burnable NearestTree(Vector3 pos)
        {
            Burnable best = null;
            float bestD = 99999f;
            for (int i = 0; i < trees.Count; i++)
            {
                Burnable tree = trees[i];
                if (tree == null || tree.dead) continue;
                float dx = tree.transform.position.x - pos.x;
                float dz = tree.transform.position.z - pos.z;
                float d = dx * dx + dz * dz;
                if (d < bestD)
                {
                    bestD = d;
                    best = tree;
                }
            }
            return best;
        }

        public int Ignite(Vector3 pos, float radius)
        {
            float r2 = radius * radius;
            int lit = 0;
            for (int n = 0; n < 2; n++)
            {
                Burnable pick = null;
                float best = r2;
                for (int i = 0; i < trees.Count; i++)
                {
                    Burnable tree = trees[i];
                    if (tree == null || tree.dead || tree.burning) continue;
                    float dx = tree.transform.position.x - pos.x;
                    float dz = tree.transform.position.z - pos.z;
                    float d = dx * dx + dz * dz;
                    if (d <= best)
                    {
                        best = d;
                        pick = tree;
                    }
                }
                if (pick == null || BurningCount() >= MaxBurning) break;
                pick.Ignite(2, pos);
                lit++;
                litByWeapon++;
            }
            return lit;
        }

        void Update()
        {
            if (GameRoot.I == null || GameRoot.I.phase != RunPhase.Combat) return;
            TickFires(Time.deltaTime);
        }

        public void TickFires(float dt)
        {
            if (dt <= 0f) return;
            bool opened = false;
            for (int i = 0; i < trees.Count; i++)
            {
                Burnable tree = trees[i];
                if (tree == null || !tree.burning || tree.dead) continue;
                tree.hp -= 18f * dt;
                tree.Tick(dt);
                tree.spreadIn -= dt;
                if (tree.spreadIn <= 0f && tree.hops > 0)
                {
                    tree.spreadIn = 1.05f;
                    tree.hops--;
                    if (SpreadFrom(tree)) spreadCount++;
                }
                if (tree.hp > 0f) continue;
                tree.dead = true;
                tree.burning = false;
                tree.Hide();
                opened = ClearStump(tree) || opened;
                deadTrees++;
                if (GameRoot.I != null && GameRoot.I.fx != null)
                {
                    GameRoot.I.fx.Scorch(tree.transform.position);
                    GameRoot.I.fx.Puff(tree.transform.position + Vector3.up, new Color(0.2f, 0.16f, 0.12f, 0.8f));
                }
                Destroy(tree.gameObject);
            }
            if (opened && GameRoot.I != null) GameRoot.I.RefreshFlow();
        }

        bool SpreadFrom(Burnable from)
        {
            if (from == null || BurningCount() >= MaxBurning) return false;
            Burnable pick = null;
            float best = SpreadReach * SpreadReach;
            Vector3 origin = from.origin;
            for (int i = 0; i < trees.Count; i++)
            {
                Burnable tree = trees[i];
                if (tree == null || tree == from || tree.dead || tree.burning) continue;
                float dx = tree.transform.position.x - from.transform.position.x;
                float dz = tree.transform.position.z - from.transform.position.z;
                float d = dx * dx + dz * dz;
                if (d > best) continue;
                float ox = tree.transform.position.x - origin.x;
                float oz = tree.transform.position.z - origin.z;
                if (ox * ox + oz * oz > BurnRadius * BurnRadius) continue;
                best = d;
                pick = tree;
            }
            if (pick == null) return false;
            pick.Ignite(from.hops, origin);
            return true;
        }

        bool ClearStump(Burnable tree)
        {
            if (GameRoot.I == null || GameRoot.I.board == null) return false;
            GridBoard board = GameRoot.I.board;
            if (!board.InBounds(tree.cellX, tree.cellZ)) return false;
            int i = board.Index(tree.cellX, tree.cellZ);
            bool was = board.staticBlocked[i];
            board.staticBlocked[i] = false;
            board.blocked[i] = false;
            return was;
        }

        public static bool KeepClear(int x, int z)
        {
            if (MapGenerator.InYard(x, z)) return true;
            if (!GameConfig.HasBase) return false;
            int dx = x - GameConfig.CpX;
            int dz = z - GameConfig.CpZ;
            if (dx < 0) dx = -dx;
            if (dz < 0) dz = -dz;
            return dx <= 7 && dz <= 7;
        }

        public void ApplyFog(FogGrid fog)
        {
            if (fog == null) return;
            Transform farm = transform.Find("Farm");
            if (farm == null) return;
            var renders = farm.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renders.Length; i++)
            {
                Renderer rend = renders[i];
                if (rend == null) continue;
                Burnable burn = rend.GetComponentInParent<Burnable>();
                if (burn != null && burn.burning)
                {
                    if (!rend.enabled) rend.enabled = true;
                    continue;
                }
                int x, z;
                if (GameRoot.I == null || GameRoot.I.board == null || !GameRoot.I.board.WorldToCell(rend.transform.position, out x, out z))
                    continue;
                int iCell = z * GameConfig.Width + x;
                bool show = fog.state != null && iCell >= 0 && iCell < fog.state.Length && fog.state[iCell] != 0;
                if (rend.enabled != show) rend.enabled = show;
            }
        }

        static Vector3 Sit(GridBoard board, int x, int z, float wx, float wz)
        {
            return new Vector3(wx, board.SurfaceY(x, z), wz);
        }

        static void Plant(GridBoard board, Transform parent, Material canopy, Material trunk, int x, int z)
        {
            if (!board.InBounds(x, z) || KeepClear(x, z) || board.IsWater(x, z)) return;
            board.BlockStatic(x, z);
            var t = ProcMesh.Visual(ProcMesh.TreeMesh(), canopy, parent, Vector3.zero, 1f);
            Vector3 p = board.Center(x, z);
            p.y = board.SurfaceY(x, z);
            t.transform.position = p;
            t.transform.localScale = Vector3.one * (0.85f + (Hash(x, z) % 5) * 0.08f);
            var bark = ProcMesh.Visual(ProcMesh.CubeMesh(), trunk, t.transform, new Vector3(0f, 0.7f, 0f), 1f);
            bark.transform.localScale = new Vector3(0.22f, 1.4f, 0.22f);
            var burn = t.AddComponent<Burnable>();
            burn.Setup(x, z);
            CityVisuals host = parent.GetComponentInParent<CityVisuals>();
            if (host != null) host.trees.Add(burn);
        }

        static void ScatterTrees(GridBoard board, MapPreset preset, Transform parent, Material canopy, Material trunk)
        {
            int cx = GameConfig.WorldX + 1;
            int cz = GameConfig.WorldZ + 1;
            for (int z = 2; z < GameConfig.Height - 2; z++)
            {
                for (int x = 2; x < GameConfig.Width - 2; x++)
                {
                    if (KeepClear(x, z) || board.IsWater(x, z)) continue;
                    if (board.CellHeight(x, z) > 2) continue;
                    if (preset == MapPreset.Bottleneck)
                    {
                        int dx = x - cx;
                        int dz = z - cz;
                        if (dx < 0) dx = -dx;
                        if (dz < 0) dz = -dz;
                        int cheb = dx > dz ? dx : dz;
                        if (dx <= 1 || dz <= 1 || (cheb >= 15 && cheb <= 20)) continue;
                    }
                    int every = preset == MapPreset.Farmland ? 16 : 9;
                    if (Hash(x, z) % every != 0) continue;
                    Plant(board, parent, canopy, trunk, x, z);
                }
            }
        }

        static void Field(GridBoard board, Transform parent, Material wheat, float x0, float x1, float z0, float z1, int seed)
        {
            float w = x1 - x0;
            float d = z1 - z0;
            var clumps = new List<ProcMesh.Stamp>();
            int count = Mathf.Clamp(Mathf.RoundToInt(w * d / 16f), 20, 64);
            for (int i = 0; i < count; i++)
            {
                float x = x0 + 0.6f + Hash(seed, i) % 1000 / 1000f * (w - 1.2f);
                float z = z0 + 0.6f + Hash(i, seed) % 1000 / 1000f * (d - 1.2f);
                float h = 0.35f + (Hash(seed + i, 3) % 5) * 0.06f;
                int cx = (int)x;
                int cz = (int)z;
                float y = board.InBounds(cx, cz) ? board.SurfaceY(cx, cz) : 0f;
                clumps.Add(new ProcMesh.Stamp
                {
                    pos = new Vector3(x, y + h * 0.5f, z),
                    scale = new Vector3(0.18f, h, 0.18f),
                    rot = Quaternion.Euler(0f, (Hash(i, seed) % 80), 0f)
                });
            }
            DropBake(parent, "Wheat", wheat, clumps);
        }

        static void FenceRow(GridBoard board, List<ProcMesh.Stamp> posts, List<ProcMesh.Stamp> rails, bool horizontal, int fixedCoord, int a, int b)
        {
            for (int i = a; i <= b; i++)
            {
                int x = horizontal ? i : fixedCoord;
                int z = horizontal ? fixedCoord : i;
                bool road = (horizontal && x >= GameConfig.WorldX && x < GameConfig.WorldX + 3) || (!horizontal && z >= GameConfig.WorldZ && z < GameConfig.WorldZ + 3);
                bool gap = Hash(x, z) % 5 == 0;
                if (road || gap || KeepClear(x, z)) continue;
                board.BlockStatic(x, z);
                Vector3 p = board.Center(x, z);
                p.y = board.SurfaceY(x, z);
                posts.Add(new ProcMesh.Stamp
                {
                    pos = p + Vector3.up * 0.45f,
                    scale = new Vector3(0.1f, 0.9f, 0.1f),
                    rot = Quaternion.identity
                });
                Vector3 rail = horizontal ? new Vector3(0.92f, 0.08f, 0.06f) : new Vector3(0.06f, 0.08f, 0.92f);
                rails.Add(new ProcMesh.Stamp { pos = p + Vector3.up * 0.35f, scale = rail, rot = Quaternion.identity });
                rails.Add(new ProcMesh.Stamp { pos = p + Vector3.up * 0.62f, scale = rail, rot = Quaternion.identity });
            }
        }

        static void Hay(GridBoard board, Transform parent, Material mat, int x, int z)
        {
            if (KeepClear(x, z)) return;
            board.BlockStatic(x, z);
            Vector3 p = board.Center(x, z);
            p.y = board.SurfaceY(x, z);
            var a = ProcMesh.Visual(ProcMesh.CubeMesh(), mat, parent, Vector3.zero, 1f);
            a.transform.position = p + new Vector3(0f, 0.28f, 0f);
            a.transform.localScale = new Vector3(0.7f, 0.5f, 0.7f);
            var b = ProcMesh.Visual(ProcMesh.CubeMesh(), mat, parent, Vector3.zero, 1f);
            b.transform.position = p + new Vector3(0.15f, 0.7f, 0.05f);
            b.transform.localScale = new Vector3(0.55f, 0.4f, 0.55f);
        }

        static void Barn(GridBoard board, Transform parent, Material red, Material wood, int x, int z)
        {
            for (int dz = 0; dz < 3; dz++)
                for (int dx = 0; dx < 4; dx++)
                    board.BlockStatic(x + dx, z + dz);
            Vector3 p = new Vector3(x + 2f, board.SurfaceY(x, z), z + 1.5f);
            var body = ProcMesh.Visual(ProcMesh.CubeMesh(), red, parent, Vector3.zero, 1f);
            body.transform.position = p + Vector3.up * 1.15f;
            body.transform.localScale = new Vector3(3.6f, 2.2f, 2.6f);
            var roof = ProcMesh.Visual(ProcMesh.CubeMesh(), wood, parent, Vector3.zero, 1f);
            roof.transform.position = p + Vector3.up * 2.45f;
            roof.transform.localScale = new Vector3(4f, 0.35f, 3f);
            var door = ProcMesh.Visual(ProcMesh.CubeMesh(), wood, parent, Vector3.zero, 1f);
            door.transform.position = p + new Vector3(0f, 0.7f, 1.32f);
            door.transform.localScale = new Vector3(1.1f, 1.3f, 0.08f);
            var loft = ProcMesh.Visual(ProcMesh.CubeMesh(), wood, parent, Vector3.zero, 1f);
            loft.transform.position = p + new Vector3(0.9f, 1.7f, 1.32f);
            loft.transform.localScale = new Vector3(0.45f, 0.35f, 0.08f);
        }

        static void Silo(GridBoard board, Transform parent, Material mat, int x, int z)
        {
            board.BlockStatic(x, z);
            board.BlockStatic(x + 1, z);
            board.BlockStatic(x, z + 1);
            board.BlockStatic(x + 1, z + 1);
            float lift = board.SurfaceY(x, z);
            var go = ProcMesh.Visual(ProcMesh.CylinderMesh(), mat, parent, Vector3.zero, 1f);
            go.transform.position = new Vector3(x + 1f, 2.1f + lift, z + 1f);
            go.transform.localScale = new Vector3(1.6f, 2.1f, 1.6f);
            var cap = ProcMesh.Visual(ProcMesh.CubeMesh(), mat, parent, Vector3.zero, 1f);
            cap.transform.position = new Vector3(x + 1f, 4.3f + lift, z + 1f);
            cap.transform.localScale = new Vector3(1.3f, 0.35f, 1.3f);
        }

        static void Shed(GridBoard board, Transform parent, Material wood, Material red, int x, int z)
        {
            board.BlockStatic(x, z);
            board.BlockStatic(x + 1, z);
            float lift = board.SurfaceY(x, z);
            var body = ProcMesh.Visual(ProcMesh.CubeMesh(), wood, parent, Vector3.zero, 1f);
            body.transform.position = new Vector3(x + 1f, 0.7f + lift, z + 0.5f);
            body.transform.localScale = new Vector3(2.2f, 1.3f, 1.6f);
            var roof = ProcMesh.Visual(ProcMesh.CubeMesh(), red, parent, Vector3.zero, 1f);
            roof.transform.position = new Vector3(x + 1f, 1.5f + lift, z + 0.5f);
            roof.transform.localScale = new Vector3(2.5f, 0.2f, 1.9f);
        }

        static void YardLight(Transform parent, Vector3 pos)
        {
            var pole = ProcMesh.Visual(ProcMesh.CubeMesh(), ProcMesh.Metal(), parent, Vector3.zero, 1f);
            pole.transform.position = pos + Vector3.up * 1.6f;
            pole.transform.localScale = new Vector3(0.08f, 3.2f, 0.08f);
            var lampMat = ProcMesh.MakeLit(new Color(1f, 0.72f, 0.35f), 0f, 0.4f);
            if (lampMat.HasProperty("_EmissionColor"))
            {
                lampMat.EnableKeyword("_EMISSION");
                lampMat.SetColor("_EmissionColor", new Color(1f, 0.55f, 0.2f) * 1.4f);
            }
            var lamp = ProcMesh.Visual(ProcMesh.CubeMesh(), lampMat, parent, Vector3.zero, 1f);
            lamp.transform.position = pos + Vector3.up * 3.3f;
            lamp.transform.localScale = new Vector3(0.28f, 0.12f, 0.28f);
            var lightGo = new GameObject("YardLight");
            lightGo.transform.SetParent(parent, false);
            lightGo.transform.position = pos + Vector3.up * 3.1f;
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.62f, 0.28f);
            light.range = 9f;
            light.intensity = 1.6f;
            light.shadows = LightShadows.None;
        }

        static void Dress(GridBoard board, MapPreset preset, Transform parent)
        {
            var rockMat = ProcMesh.MakeLit(new Color(0.46f, 0.34f, 0.26f), 0.08f, 0.16f);
            var reedMat = ProcMesh.MakeLit(new Color(0.30f, 0.46f, 0.20f), 0.02f, 0.08f);
            var rocks = new List<ProcMesh.Stamp>();
            var reeds = new List<ProcMesh.Stamp>();
            int cx = GameConfig.WorldX + 1;
            int cz = GameConfig.WorldZ + 1;
            for (int z = 1; z < GameConfig.Height - 1; z++)
            {
                for (int x = 1; x < GameConfig.Width - 1; x++)
                {
                    if (KeepClear(x, z)) continue;
                    int h = Hash(x, z);
                    Vector3 p = board.Center(x, z);
                    p.y = board.SurfaceY(x, z);
                    if (board.IsWater(x, z))
                    {
                        if (h % 3 != 0) continue;
                        reeds.Add(new ProcMesh.Stamp
                        {
                            pos = p + new Vector3((h % 5) * 0.05f, 0.28f, 0f),
                            scale = new Vector3(0.05f, 0.55f, 0.05f),
                            rot = Quaternion.Euler(0f, h % 80, 8f)
                        });
                        continue;
                    }
                    if (preset == MapPreset.Bottleneck)
                    {
                        int dx = x - cx;
                        int dz = z - cz;
                        if (dx < 0) dx = -dx;
                        if (dz < 0) dz = -dz;
                        if (dx <= 1 || dz <= 1) continue;
                    }
                    int height = board.CellHeight(x, z);
                    bool ridge = height >= 3 && h % 2 == 0;
                    bool pebble = height <= 2 && h % 23 == 0;
                    if (!ridge && !pebble) continue;
                    float s = ridge ? 0.45f + (h % 4) * 0.08f : 0.22f;
                    rocks.Add(new ProcMesh.Stamp
                    {
                        pos = p + Vector3.up * (s * 0.35f),
                        scale = new Vector3(s, s * 0.55f, s * 0.8f),
                        rot = Quaternion.Euler(0f, h % 90, 0f)
                    });
                }
            }
            DropBake(parent, "Rocks", rockMat, rocks);
            DropBake(parent, "Reeds", reedMat, reeds);
        }

        static void DropBake(Transform parent, string name, Material mat, List<ProcMesh.Stamp> stamps)
        {
            if (stamps == null || stamps.Count == 0) return;
            var go = ProcMesh.Visual(ProcMesh.Bake(stamps), mat, parent, Vector3.zero, 1f);
            go.name = name;
        }

        static Texture2D Speckle(Color a, Color b, Color c)
        {
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    int h = Hash(x, y);
                    Color col = h % 11 == 0 ? c : h % 3 == 0 ? b : a;
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            return tex;
        }

        static Texture2D Rows(Color crop, Color soil)
        {
            var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;
            for (int y = 0; y < 32; y++)
            {
                bool row = (y % 4) >= 1 && (y % 4) <= 2;
                for (int x = 0; x < 32; x++)
                {
                    bool tuft = row && Hash(x, y) % 4 != 0;
                    tex.SetPixel(x, y, tuft ? crop : soil);
                }
            }
            tex.Apply();
            return tex;
        }

        static Material Textured(Texture2D tex, Vector2 tile)
        {
            var mat = ProcMesh.MakeLit(Color.white, 0.02f, 0.08f);
            mat.mainTexture = tex;
            mat.mainTextureScale = tile;
            return mat;
        }

        static void Quad(Transform parent, string name, Material mat, Vector3 pos, Vector3 scale)
        {
            var go = ProcMesh.Visual(ProcMesh.CubeMesh(), mat, parent, Vector3.zero, 1f);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale.x, 0.05f, scale.z);
            var rend = go.GetComponent<Renderer>();
            if (rend != null) rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static void Smoke(Transform parent, Vector3 pos)
        {
            var go = new GameObject("Smoke");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var smokeRend = ps.GetComponent<ParticleSystemRenderer>();
            smokeRend.renderMode = ParticleSystemRenderMode.Mesh;
            smokeRend.mesh = ProcMesh.CubeMesh();
            smokeRend.material = ProcMesh.MakeLit(new Color(0.35f, 0.28f, 0.24f), 0f, 0.05f);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 4.5f;
            main.startSpeed = 0.35f;
            main.startSize = 0.8f;
            main.startColor = new Color(0.22f, 0.18f, 0.16f, 0.22f);
            main.maxParticles = 24;
            var emission = ps.emission;
            emission.rateOverTime = 3f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 6f;
            shape.radius = 0.12f;
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = new ParticleSystem.MinMaxCurve(0f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.7f);
        }

        public static void ApplyAtmosphere(Camera cam)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = ArtPalette.Fog;
            RenderSettings.fogStartDistance = 48f;
            RenderSettings.fogEndDistance = 130f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.40f, 0.26f, 0.22f);
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = ArtPalette.Sky;
            }
            Light sun = null;
            Light[] lights = Object.FindObjectsOfType<Light>();
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional) { sun = lights[i]; break; }
            }
            if (sun == null)
            {
                var go = new GameObject("Sun");
                sun = go.AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            sun.color = ArtPalette.Sun;
            sun.intensity = 1.55f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(24f, -38f, 0f);

            var fillGo = new GameObject("Fill");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = ArtPalette.Fill;
            fill.intensity = 0.55f;
            fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(36f, 148f, 0f);

            var bounceGo = new GameObject("Bounce");
            var bounce = bounceGo.AddComponent<Light>();
            bounce.type = LightType.Directional;
            bounce.color = new Color(1f, 0.42f, 0.16f);
            bounce.intensity = 0.48f;
            bounce.shadows = LightShadows.None;
            bounce.transform.rotation = Quaternion.Euler(8f, 20f, 0f);
        }

        public static int Hash(int x, int z)
        {
            int n = x * 374761393 + z * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            return n & 0x7fffffff;
        }
    }
}

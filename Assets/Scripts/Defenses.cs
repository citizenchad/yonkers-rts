using System.Collections.Generic;
using UnityEngine;

namespace Yonkers
{
    public class Structure : MonoBehaviour
    {
        public Health health;
        public Transform bar;
        public Transform barFill;
        public int cellX;
        public int cellZ;
        public int footW = 1;
        public int footH = 1;
        public int cost;
        public bool starter;

        void LateUpdate()
        {
            if (bar == null || health == null) return;
            bool show = health.current > 0f && health.current < health.max - 0.5f;
            if (bar.gameObject.activeSelf != show) bar.gameObject.SetActive(show);
            if (!show) return;
            Camera cam = Camera.main;
            if (cam != null) bar.rotation = cam.transform.rotation;
            float frac = Mathf.Clamp01(health.Fraction);
            if (barFill != null)
            {
                barFill.localScale = new Vector3(frac, 1f, 1f);
                barFill.localPosition = new Vector3((frac - 1f) * 0.4f, 0f, 0f);
            }
        }
    }

    public class Wall : Structure { }
    public class Turret : Structure
    {
        public float cooldown;
        public float aim;
        public float range = GameConfig.TurretRange;
        public float damage = GameConfig.TurretDamage;
        public float interval = GameConfig.TurretInterval;
        public bool heavy;
    }
    public class CommandPost : Structure { }

    public class Defenses : MonoBehaviour
    {
        public GridBoard board;
        public CommandPost command;
        public readonly List<Wall> walls = new List<Wall>();
        public readonly List<Turret> turrets = new List<Turret>();
        float shakeCd;
        bool dirty;
        Transform factionFlag;

        public int TurretCount { get { return turrets.Count; } }
        public int WallCount { get { return walls.Count; } }
        public float CpFraction { get { return command != null && command.health != null ? command.health.Fraction : 0f; } }

        public void ShowFaction(Color color)
        {
            if (command == null) return;
            if (factionFlag == null)
            {
                var flag = ProcMesh.Visual(ProcMesh.CubeMesh(), ProcMesh.MakeLit(color, 0.08f, 0.25f), command.transform, new Vector3(0f, 2.55f, 0.35f), 1f);
                flag.name = "Faction";
                flag.transform.localScale = new Vector3(0.7f, 0.34f, 0.08f);
                factionFlag = flag.transform;
            }
            var rend = factionFlag.GetComponent<Renderer>();
            if (rend != null) rend.material.color = color;
        }

        public void Init(GridBoard grid)
        {
            board = grid;
            command = CreatePost();
            for (int x = GameConfig.YardMinX; x <= GameConfig.YardMaxX; x++)
            {
                if (x >= GameConfig.CpX && x < GameConfig.CpX + GameConfig.CpW) continue;
                PlaceWall(x, GameConfig.YardMinZ, true);
                PlaceWall(x, GameConfig.YardMaxZ, true);
            }
            for (int z = GameConfig.YardMinZ + 1; z <= GameConfig.YardMaxZ - 1; z++)
            {
                if (z >= GameConfig.CpZ && z < GameConfig.CpZ + GameConfig.CpH) continue;
                PlaceWall(GameConfig.YardMinX, z, true);
                PlaceWall(GameConfig.YardMaxX, z, true);
            }
            Touch();
        }

        public void ResetForRun()
        {
            for (int i = turrets.Count - 1; i >= 0; i--)
                if (turrets[i] != null) Destroy(turrets[i].gameObject);
            turrets.Clear();
            for (int i = walls.Count - 1; i >= 0; i--)
            {
                Wall wall = walls[i];
                if (wall == null) { walls.RemoveAt(i); continue; }
                if (!wall.starter)
                {
                    Destroy(wall.gameObject);
                    walls.RemoveAt(i);
                    continue;
                }
                wall.gameObject.SetActive(true);
                wall.health.Init(GameConfig.WallHp);
            }
            if (command != null)
            {
                command.gameObject.SetActive(true);
                command.health.Init(GameConfig.CpHp);
            }
            Touch();
        }

        public bool CanOccupy(int x, int z)
        {
            if (board == null || !board.InBuildZone(x, z)) return false;
            if (board.staticBlocked[board.Index(x, z)]) return false;
            return At(x, z) == null;
        }

        public Structure At(int x, int z)
        {
            if (Contains(command, x, z)) return command;
            for (int i = 0; i < walls.Count; i++)
                if (walls[i] != null && walls[i].gameObject.activeSelf && Contains(walls[i], x, z)) return walls[i];
            for (int i = 0; i < turrets.Count; i++)
                if (turrets[i] != null && turrets[i].gameObject.activeSelf && Contains(turrets[i], x, z)) return turrets[i];
            return null;
        }

        public bool PlaceWall(int x, int z, bool starter)
        {
            if (!CanOccupy(x, z)) return false;
            var wall = Make<Wall>("Wall", x, z, 1, 1, GameConfig.WallHp, ProcMesh.WallMesh(), ProcMesh.Concrete(), 0f);
            wall.starter = starter;
            wall.cost = GameConfig.WallCost;
            wall.health.Died += () => OnDestroyed(wall);
            walls.Add(wall);
            Touch();
            return true;
        }

        public bool PlaceTurret(int x, int z)
        {
            if (turrets.Count >= 12 || !CanOccupy(x, z)) return false;
            var turret = Make<Turret>("Turret", x, z, 1, 1, GameConfig.TurretHp, ProcMesh.TurretMesh(), ProcMesh.OliveDark(), 0f);
            turret.cost = GameConfig.TurretCost;
            turret.range = GameConfig.TurretRange;
            turret.damage = GameConfig.TurretDamage;
            turret.interval = GameConfig.TurretInterval;
            turret.health.Died += () => OnDestroyed(turret);
            turrets.Add(turret);
            Touch();
            return true;
        }

        public int CannonCount()
        {
            int n = 0;
            for (int i = 0; i < turrets.Count; i++)
                if (turrets[i] != null && turrets[i].heavy) n++;
            return n;
        }

        public bool PlaceCannon(int x, int z)
        {
            if (turrets.Count >= 12 || CannonCount() >= 6 || !CanOccupy(x, z)) return false;
            var turret = Make<Turret>("Cannon", x, z, 1, 1, GameConfig.CannonHp, ProcMesh.CannonMesh(), ProcMesh.Olive(), 0f);
            turret.cost = GameConfig.CannonCost;
            turret.heavy = true;
            turret.range = GameConfig.CannonRange;
            turret.damage = GameConfig.CannonDamage;
            turret.interval = GameConfig.CannonInterval;
            turret.health.Died += () => OnDestroyed(turret);
            turrets.Add(turret);
            Touch();
            return true;
        }

        public bool TrySell(int x, int z, out int refund)
        {
            refund = 0;
            Structure s = At(x, z);
            if (s == null || s == command) return false;
            refund = s.starter ? 0 : s.cost / 2;
            Turret turret = s as Turret;
            if (turret != null) turrets.Remove(turret);
            Wall wall = s as Wall;
            if (wall != null) walls.Remove(wall);
            Destroy(s.gameObject);
            Touch();
            return true;
        }

        public Structure Nearest(Vector3 pos, float reach)
        {
            float best = reach * reach;
            Structure pick = null;
            Consider(command, pos, ref best, ref pick);
            for (int i = 0; i < walls.Count; i++) Consider(walls[i], pos, ref best, ref pick);
            for (int i = 0; i < turrets.Count; i++) Consider(turrets[i], pos, ref best, ref pick);
            return pick;
        }

        public Structure MostDamaged(Vector3 pos, float reach)
        {
            float bestScore = 9999f;
            Structure pick = null;
            ConsiderHeal(command, pos, reach, ref bestScore, ref pick);
            for (int i = 0; i < walls.Count; i++) ConsiderHeal(walls[i], pos, reach, ref bestScore, ref pick);
            for (int i = 0; i < turrets.Count; i++) ConsiderHeal(turrets[i], pos, reach, ref bestScore, ref pick);
            return pick;
        }

        public void ApplyOccupancy()
        {
            board.CopyStatic();
            Occupy(command);
            for (int i = 0; i < walls.Count; i++) Occupy(walls[i]);
            for (int i = 0; i < turrets.Count; i++) Occupy(turrets[i]);
        }

        void Update()
        {
            if (shakeCd > 0f) shakeCd -= Time.deltaTime;
            if (GameRoot.I == null || GameRoot.I.phase != RunPhase.Combat) return;
            float dt = Time.deltaTime;
            float mul = GameRoot.I.damageMul;
            for (int i = 0; i < turrets.Count; i++) TickTurret(turrets[i], dt, mul);
        }

        void LateUpdate()
        {
            if (!dirty || GameRoot.I == null) return;
            dirty = false;
            GameRoot.I.RefreshFlow();
        }

        void TickTurret(Turret turret, float dt, float mul)
        {
            if (turret == null || !turret.gameObject.activeSelf) return;
            turret.cooldown -= dt;
            turret.aim -= dt;
            float range = turret.range > 0f ? turret.range : GameConfig.TurretRange;
            ZombieAgent target = null;
            if (GameRoot.I.horde != null)
                target = GameRoot.I.horde.FindNearest(turret.transform.position, range);
            if (target == null) return;
            Vector3 aim = target.transform.position - turret.transform.position;
            aim.y = 0f;
            if (aim.sqrMagnitude > 0.01f) turret.transform.rotation = Quaternion.LookRotation(aim);
            if (turret.cooldown > 0f) return;
            turret.cooldown = turret.interval > 0f ? turret.interval : GameConfig.TurretInterval;
            float hit = (turret.damage > 0f ? turret.damage : GameConfig.TurretDamage) * mul;
            if (turret.heavy && GameRoot.I.horde != null)
            {
                GameRoot.I.horde.DamageRadius(target.transform.position, 1.15f, hit);
                if (GameRoot.I.fx != null) GameRoot.I.fx.Boom(target.transform.position);
            }
            else target.Hit(hit);
            if (GameRoot.I.fx != null)
            {
                Vector3 muzzle = turret.transform.position + turret.transform.forward * (turret.heavy ? 1.05f : 0.7f) + Vector3.up * 0.7f;
                GameRoot.I.fx.Tracer(muzzle, target.transform.position + Vector3.up * 0.8f);
            }
        }

        CommandPost CreatePost()
        {
            var post = Make<CommandPost>("Command Post", GameConfig.CpX, GameConfig.CpZ, GameConfig.CpW, GameConfig.CpH,
                GameConfig.CpHp, ProcMesh.SupportMesh(), ProcMesh.Olive(), 0f);
            post.cost = 0;
            post.health.Died += () => { if (GameRoot.I != null) GameRoot.I.EndRun(false); };
            post.health.Damaged += OnCpDamaged;
            var antenna = ProcMesh.Visual(ProcMesh.CubeMesh(), ProcMesh.Metal(), post.transform, new Vector3(0.2f, 2.1f, -0.2f), 1f);
            antenna.transform.localScale = new Vector3(0.05f, 1.4f, 0.05f);
            return post;
        }

        void OnCpDamaged()
        {
            if (shakeCd > 0f || GameRoot.I == null || GameRoot.I.cam == null) return;
            shakeCd = 0.22f;
            GameRoot.I.cam.Shake(0.1f);
        }

        T Make<T>(string name, int x, int z, int fw, int fh, float hp, Mesh mesh, Material mat, float y) where T : Structure
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = FootCenter(x, z, fw, fh);
            var structure = go.AddComponent<T>();
            structure.cellX = x;
            structure.cellZ = z;
            structure.footW = fw;
            structure.footH = fh;
            structure.health = go.AddComponent<Health>();
            structure.health.Init(hp);
            ProcMesh.Visual(mesh, mat, go.transform, new Vector3(0f, y, 0f), 1f);
            BuildBar(structure, 1.6f + y);
            return structure;
        }

        static void BuildBar(Structure structure, float height)
        {
            var back = ProcMesh.Visual(ProcMesh.CubeMesh(), ProcMesh.MakeLit(new Color(0.15f, 0.05f, 0.05f), 0f, 0f), structure.transform, new Vector3(0f, height, 0f), 1f);
            back.transform.localScale = new Vector3(0.8f, 0.08f, 0.08f);
            var fill = ProcMesh.Visual(ProcMesh.CubeMesh(), ProcMesh.MakeLit(new Color(0.75f, 0.2f, 0.15f), 0f, 0f), back.transform, Vector3.zero, 1f);
            fill.transform.localScale = Vector3.one;
            structure.bar = back.transform;
            structure.barFill = fill.transform;
            back.SetActive(false);
        }

        Vector3 FootCenter(int x, int z, int w, int h)
        {
            float y = board != null ? board.SurfaceY(x, z) : 0f;
            return new Vector3((x + w * 0.5f) * GameConfig.Cell, y, (z + h * 0.5f) * GameConfig.Cell);
        }

        public void Rebuild(GridBoard next)
        {
            board = next;
            for (int i = transform.childCount - 1; i >= 0; i--)
                Destroy(transform.GetChild(i).gameObject);
            walls.Clear();
            turrets.Clear();
            command = null;
            factionFlag = null;
            Init(next);
        }

        static bool Contains(Structure s, int x, int z)
        {
            if (s == null || !s.gameObject.activeSelf) return false;
            return x >= s.cellX && x < s.cellX + s.footW && z >= s.cellZ && z < s.cellZ + s.footH;
        }

        void Occupy(Structure s)
        {
            if (s == null || !s.gameObject.activeSelf || s.health == null || s.health.current <= 0f) return;
            for (int dz = 0; dz < s.footH; dz++)
                for (int dx = 0; dx < s.footW; dx++)
                    if (board.InBounds(s.cellX + dx, s.cellZ + dz))
                        board.blocked[board.Index(s.cellX + dx, s.cellZ + dz)] = true;
        }

        void OnDestroyed(Structure s)
        {
            if (s != null) s.gameObject.SetActive(false);
            if (GameRoot.I != null && GameRoot.I.fx != null && s != null)
                GameRoot.I.fx.Puff(s.transform.position, new Color(0.45f, 0.4f, 0.32f, 0.8f));
            Touch();
        }

        void Touch() { dirty = true; }

        static void Consider(Structure s, Vector3 pos, ref float best, ref Structure pick)
        {
            if (s == null || !s.gameObject.activeSelf || s.health == null || s.health.current <= 0f) return;
            Vector3 closest = Closest(s, pos);
            float dx = closest.x - pos.x;
            float dz = closest.z - pos.z;
            float d = dx * dx + dz * dz;
            if (d < best)
            {
                best = d;
                pick = s;
            }
        }

        static void ConsiderHeal(Structure s, Vector3 pos, float reach, ref float bestScore, ref Structure pick)
        {
            if (s == null || !s.gameObject.activeSelf || s.health == null || s.health.current <= 0f) return;
            if (s.health.current >= s.health.max - 0.5f) return;
            Vector3 closest = Closest(s, pos);
            float dx = closest.x - pos.x;
            float dz = closest.z - pos.z;
            if (dx * dx + dz * dz > reach * reach) return;
            if (s.health.Fraction < bestScore)
            {
                bestScore = s.health.Fraction;
                pick = s;
            }
        }

        static Vector3 Closest(Structure s, Vector3 pos)
        {
            float minX = s.cellX * GameConfig.Cell;
            float maxX = (s.cellX + s.footW) * GameConfig.Cell;
            float minZ = s.cellZ * GameConfig.Cell;
            float maxZ = (s.cellZ + s.footH) * GameConfig.Cell;
            return new Vector3(Mathf.Clamp(pos.x, minX, maxX), 0f, Mathf.Clamp(pos.z, minZ, maxZ));
        }
    }
}

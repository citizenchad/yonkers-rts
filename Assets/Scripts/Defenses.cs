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
        public ProducerKind producer;
        public readonly System.Collections.Generic.List<UnitKind> queue = new System.Collections.Generic.List<UnitKind>();
        public float train;
        public int plantStep;
        public bool auto;
        public UnitKind autoKind;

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

    public class Wall : Structure
    {
        public int tier;
    }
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
    public class Trap : Structure
    {
        public int kind;
    }

    public class Defenses : MonoBehaviour
    {
        public GridBoard board;
        public CommandPost command;
        public readonly List<Wall> walls = new List<Wall>();
        public readonly List<Turret> turrets = new List<Turret>();
        public readonly List<Structure> yards = new List<Structure>();
        public readonly List<Trap> traps = new List<Trap>();
        float shakeCd;
        bool dirty;
        Transform factionFlag;
        Transform yardRoot;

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
                wall.tier = 0;
                wall.health.Init(FactionCatalog.WallHp(FactionCatalog.Active()));
                FitWall(wall);
            }
            for (int i = yards.Count - 1; i >= 0; i--)
                if (yards[i] != null) Destroy(yards[i].gameObject);
            yards.Clear();
            for (int i = traps.Count - 1; i >= 0; i--)
                if (traps[i] != null) Destroy(traps[i].gameObject);
            traps.Clear();
            if (board != null && board.trap != null)
                for (int i = 0; i < board.trap.Length; i++) board.trap[i] = 0;
            if (command != null)
            {
                command.gameObject.SetActive(true);
                command.health.Init(GameConfig.CpHp);
                command.queue.Clear();
                command.train = 0f;
                command.producer = FactionCatalog.Role(FactionCatalog.Active()) == FactionRole.Air ? ProducerKind.Airport : ProducerKind.None;
            }
            if (GameRoot.I != null) GameRoot.I.selected = null;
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
            for (int i = 0; i < yards.Count; i++)
                if (yards[i] != null && yards[i].gameObject.activeSelf && Contains(yards[i], x, z)) return yards[i];
            for (int i = 0; i < traps.Count; i++)
                if (traps[i] != null && traps[i].gameObject.activeSelf && Contains(traps[i], x, z)) return traps[i];
            return null;
        }

        public bool PlaceWall(int x, int z, bool starter, bool alongX)
        {
            if (!CanOccupy(x, z)) return false;
            int faction = FactionCatalog.Active();
            FactionRole role = FactionCatalog.Role(faction);
            var wall = Make<Wall>("Wall", x, z, 1, 1, FactionCatalog.WallHp(faction), ProcMesh.WallFor(role), ProcMesh.FactionMat(faction, role == FactionRole.Ground), 0f);
            if (wall.transform.childCount > 0) FactionLook.Wall(wall.transform.GetChild(0), faction);
            if (!alongX) wall.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            wall.starter = starter;
            wall.tier = 0;
            wall.cost = FactionCatalog.WallCost(faction);
            wall.health.Died += () => OnDestroyed(wall);
            walls.Add(wall);
            Touch();
            return true;
        }

        public bool UpgradeWall(Wall wall)
        {
            if (wall == null || !wall.gameObject.activeSelf) return false;
            int faction = FactionCatalog.Active();
            if (wall.tier >= FactionCatalog.MaxWallTier(faction)) return false;
            wall.tier++;
            float bonus = FactionCatalog.UpgradeHp(faction);
            wall.health.max += bonus;
            wall.health.current += bonus;
            FitWall(wall);
            return true;
        }

        static void FitWall(Wall wall)
        {
            if (wall == null || wall.transform.childCount == 0) return;
            Transform vis = wall.transform.GetChild(0);
            if (vis == wall.bar) return;
            vis.localScale = new Vector3(1f, 1f + wall.tier * 0.22f, 1f);
        }

        public bool PlaceTurret(int x, int z)
        {
            if (turrets.Count >= 12 || !CanOccupy(x, z)) return false;
            int faction = FactionCatalog.Active();
            float hp, range, damage, interval;
            int cost;
            FactionCatalog.TurretStats(faction, out hp, out range, out damage, out interval, out cost);
            if (GameRoot.I != null && (GameRoot.I.tech & 2) != 0) range += 1.5f;
            var turret = Make<Turret>("Turret", x, z, 1, 1, hp, ProcMesh.TurretFor(FactionCatalog.Role(faction)), ProcMesh.FactionMat(faction, true), 0f);
            if (turret.transform.childCount > 0) FactionLook.Turret(turret.transform.GetChild(0), faction);
            turret.cost = cost;
            turret.range = range;
            turret.damage = damage;
            turret.interval = interval;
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

        public int ProducerCount(ProducerKind kind)
        {
            int n = 0;
            for (int i = 0; i < yards.Count; i++)
                if (yards[i] != null && yards[i].gameObject.activeSelf && yards[i].producer == kind) n++;
            return n;
        }

        public bool CanPlaceProducer(ProducerKind kind, int x, int z)
        {
            int faction = FactionCatalog.Active();
            if (!FactionCatalog.Allows(faction, kind)) return false;
            if (ProducerCount(kind) >= FactionCatalog.ProducerCap(faction, kind)) return false;
            for (int dz = 0; dz < 2; dz++)
                for (int dx = 0; dx < 2; dx++)
                    if (!CanOccupy(x + dx, z + dz)) return false;
            return true;
        }

        public bool PlaceProducer(ProducerKind kind, int x, int z)
        {
            if (!CanPlaceProducer(kind, x, z)) return false;
            int faction = FactionCatalog.Active();
            Mesh mesh = ProcMesh.BarracksMesh();
            if (kind == ProducerKind.Airport) mesh = ProcMesh.AirportMesh();
            else if (kind == ProducerKind.Plant) mesh = ProcMesh.PlantMesh();
            var yard = Make<Structure>(FactionCatalog.ProducerName(faction, kind), x, z, 2, 2,
                FactionCatalog.ProducerHp(faction, kind), mesh, ProcMesh.FactionMat(faction, false), 0f);
            if (yard.transform.childCount > 0) FactionLook.Building(yard.transform.GetChild(0), faction, kind == ProducerKind.Plant, kind == ProducerKind.Airport);
            yard.producer = kind;
            yard.cost = FactionCatalog.ProducerCost(faction, kind);
            yard.health.Died += () => OnDestroyed(yard);
            yards.Add(yard);
            Touch();
            return true;
        }

        public int Pending(UnitKind kind)
        {
            int n = CountQueued(command, kind);
            for (int i = 0; i < yards.Count; i++) n += CountQueued(yards[i], kind);
            return n;
        }

        static int CountQueued(Structure s, UnitKind kind)
        {
            if (s == null || !s.gameObject.activeSelf) return 0;
            int n = 0;
            for (int i = 0; i < s.queue.Count; i++)
                if (s.queue[i] == kind) n++;
            return n;
        }

        public bool PlaceCannon(int x, int z)
        {
            int faction = FactionCatalog.Active();
            if (!FactionCatalog.AllowsCannon(faction)) return false;
            if (turrets.Count >= 12 || CannonCount() >= 6 || !CanOccupy(x, z)) return false;
            float hp, range, damage, interval;
            int cost;
            FactionCatalog.CannonStats(faction, out hp, out range, out damage, out interval, out cost);
            var turret = Make<Turret>("Cannon", x, z, 1, 1, hp, ProcMesh.CannonMesh(), ProcMesh.FactionMat(faction, true), 0f);
            if (turret.transform.childCount > 0) FactionLook.Turret(turret.transform.GetChild(0), faction);
            turret.cost = cost;
            turret.heavy = true;
            turret.range = range;
            turret.damage = damage;
            turret.interval = interval;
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
            if (GameRoot.I != null)
            {
                int faction = FactionCatalog.Active();
                for (int i = 0; i < s.queue.Count; i++)
                    refund += FactionCatalog.Cost(faction, s.queue[i]);
            }
            Turret turret = s as Turret;
            if (turret != null) turrets.Remove(turret);
            Wall wall = s as Wall;
            if (wall != null) walls.Remove(wall);
            yards.Remove(s);
            if (GameRoot.I != null && GameRoot.I.selected == s) GameRoot.I.selected = null;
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
            for (int i = 0; i < yards.Count; i++) Consider(yards[i], pos, ref best, ref pick);
            return pick;
        }

        public Structure MostDamaged(Vector3 pos, float reach)
        {
            float bestScore = 9999f;
            Structure pick = null;
            ConsiderHeal(command, pos, reach, ref bestScore, ref pick);
            for (int i = 0; i < walls.Count; i++) ConsiderHeal(walls[i], pos, reach, ref bestScore, ref pick);
            for (int i = 0; i < turrets.Count; i++) ConsiderHeal(turrets[i], pos, reach, ref bestScore, ref pick);
            for (int i = 0; i < yards.Count; i++) ConsiderHeal(yards[i], pos, reach, ref bestScore, ref pick);
            return pick;
        }

        public void ApplyOccupancy()
        {
            board.CopyStatic();
            Occupy(command);
            for (int i = 0; i < walls.Count; i++) Occupy(walls[i]);
            for (int i = 0; i < turrets.Count; i++) Occupy(turrets[i]);
            for (int i = 0; i < yards.Count; i++) Occupy(yards[i]);
        }

        void Update()
        {
            if (shakeCd > 0f) shakeCd -= Time.deltaTime;
            if (GameRoot.I == null || GameRoot.I.phase != RunPhase.Combat) return;
            float dt = Time.deltaTime;
            float mul = GameRoot.I.damageMul;
            for (int i = 0; i < turrets.Count; i++) TickTurret(turrets[i], dt, mul);
            if (command != null && command.producer != ProducerKind.None) TickProducer(command, dt);
            for (int i = 0; i < yards.Count; i++) TickProducer(yards[i], dt);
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
                CityVisuals.TryScorch(target.transform.position, true);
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
            int faction = FactionCatalog.Active();
            Mesh postMesh = ProcMesh.BarracksMesh();
            if (FactionCatalog.Role(faction) == FactionRole.Air) postMesh = ProcMesh.AirportMesh();
            else if (FactionCatalog.Role(faction) == FactionRole.Ground) postMesh = ProcMesh.PlantMesh();
            var post = Make<CommandPost>("Command Post", GameConfig.CpX, GameConfig.CpZ, GameConfig.CpW, GameConfig.CpH,
                GameConfig.CpHp, postMesh, ProcMesh.FactionMat(faction, false), 0f);
            post.cost = 0;
            post.producer = FactionCatalog.Role(faction) == FactionRole.Air ? ProducerKind.Airport : ProducerKind.None;
            post.health.Died += () => { if (GameRoot.I != null) GameRoot.I.EndRun(false); };
            post.health.Damaged += OnCpDamaged;
            if (post.transform.childCount > 0)
                FactionLook.Building(post.transform.GetChild(0), faction, FactionCatalog.Role(faction) == FactionRole.Ground, FactionCatalog.Role(faction) == FactionRole.Air);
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
            EnsureRoot();
            var go = new GameObject(name);
            go.transform.SetParent(yardRoot, false);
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

        public void ClearBuilt()
        {
            Wipe();
        }

        public void Rebuild(GridBoard next)
        {
            board = next;
            Wipe();
            Init(next);
        }

        void Wipe()
        {
            EnsureRoot();
            for (int i = yardRoot.childCount - 1; i >= 0; i--)
            {
                GameObject child = yardRoot.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }
            walls.Clear();
            turrets.Clear();
            yards.Clear();
            traps.Clear();
            command = null;
            factionFlag = null;
        }

        void EnsureRoot()
        {
            if (yardRoot != null) return;
            var go = new GameObject("Defenses");
            go.transform.SetParent(transform, false);
            yardRoot = go.transform;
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

        void TickProducer(Structure yard, float dt)
        {
            if (yard == null || !yard.gameObject.activeSelf || yard.health == null || yard.health.current <= 0f) return;
            if (yard.producer == ProducerKind.Plant) TickPlant(yard, dt);
            else TickQueue(yard, dt);
        }

        void TickPlant(Structure yard, float dt)
        {
            int faction = FactionCatalog.Active();
            UnitKind next = yard.plantStep % 2 == 0 ? UnitKind.Tank : UnitKind.Artillery;
            if (yard.queue.Count == 0)
            {
                if (GameRoot.I == null || GameRoot.I.army == null) return;
                int cost = FactionCatalog.Cost(faction, next);
                if (GameRoot.I.supplies < cost) return;
                if (GameRoot.I.army.Count(next) + Pending(next) >= FactionCatalog.Cap(faction, next)) return;
                GameRoot.I.supplies -= cost;
                yard.queue.Add(next);
                yard.train = 0f;
            }
            yard.train += dt;
            if (yard.train < FactionCatalog.TrainTime(faction, next)) return;
            if (!Launch(yard, next)) return;
            yard.queue.Clear();
            yard.train = 0f;
            yard.plantStep++;
        }

        public void Reveal(FogGrid fog)
        {
            if (fog == null) return;
            if (command != null && command.gameObject.activeSelf)
                fog.Reveal(command.cellX, command.cellZ, 14 + SkillTree.SightBonus());
            for (int i = 0; i < turrets.Count; i++)
                if (turrets[i] != null && turrets[i].gameObject.activeSelf)
                    fog.Reveal(turrets[i].cellX, turrets[i].cellZ, 8);
            for (int i = 0; i < yards.Count; i++)
                if (yards[i] != null && yards[i].gameObject.activeSelf)
                    fog.Reveal(yards[i].cellX, yards[i].cellZ, 8);
        }

        public bool PlaceTrap(int x, int z, int kind)
        {
            if (!CanOccupy(x, z) || board.trap == null) return false;
            int cost = kind == 1 ? 18 : 22;
            Color color = kind == 1 ? new Color(0.72f, 0.22f, 0.16f) : new Color(0.25f, 0.55f, 0.72f);
            var trap = Make<Trap>(kind == 1 ? "Mine" : "Slow", x, z, 1, 1, 80f, ProcMesh.CubeMesh(), ProcMesh.MakeLit(color, 0.2f, 0.3f), 0.08f);
            trap.transform.localScale = new Vector3(0.55f, 0.12f, 0.55f);
            trap.kind = kind;
            trap.cost = cost;
            trap.health.Died += () => OnDestroyed(trap);
            traps.Add(trap);
            board.trap[board.Index(x, z)] = (byte)kind;
            Touch();
            return true;
        }

        public void BlowMine(int x, int z)
        {
            if (board == null || board.trap == null || !board.InBounds(x, z)) return;
            board.trap[board.Index(x, z)] = 0;
            Trap found = null;
            for (int i = 0; i < traps.Count; i++)
                if (traps[i] != null && traps[i].kind == 1 && traps[i].cellX == x && traps[i].cellZ == z) found = traps[i];
            if (GameRoot.I != null && GameRoot.I.horde != null)
                GameRoot.I.horde.DamageRadius(board.Center(x, z), 1.35f, 48f);
            if (GameRoot.I != null && GameRoot.I.fx != null)
                GameRoot.I.fx.Explosion(board.Center(x, z) + Vector3.up * 0.2f);
            if (found != null) found.health.Damage(999f);
        }

        void TickQueue(Structure yard, float dt)
        {
            if (yard.queue.Count == 0)
            {
                if (yard.auto && GameRoot.I != null)
                    GameRoot.I.EnqueueOn(yard, yard.autoKind);
                if (yard.queue.Count == 0)
                {
                    yard.train = 0f;
                    return;
                }
            }
            UnitKind kind = yard.queue[0];
            yard.train += dt;
            if (yard.train < FactionCatalog.TrainTime(FactionCatalog.Active(), kind)) return;
            if (!Launch(yard, kind)) return;
            yard.queue.RemoveAt(0);
            yard.train = 0f;
        }

        bool Launch(Structure yard, UnitKind kind)
        {
            if (GameRoot.I == null || GameRoot.I.army == null) return false;
            if (FactionCatalog.Flies(kind))
                return GameRoot.I.army.Deploy(kind, yard.cellX, yard.cellZ);
            int x, z;
            if (!FindPad(yard, out x, out z)) return false;
            return GameRoot.I.army.Deploy(kind, x, z);
        }

        bool FindPad(Structure yard, out int x, out int z)
        {
            x = yard.cellX;
            z = yard.cellZ;
            for (int r = 1; r <= 3; r++)
            {
                for (int dz = -r; dz <= r; dz++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int cx = yard.cellX + dx;
                        int cz = yard.cellZ + dz;
                        if (Contains(yard, cx, cz)) continue;
                        if (board == null || !board.WalkableCell(cx, cz) || board.IsWater(cx, cz)) continue;
                        if (GameRoot.I.army != null && !GameRoot.I.army.CellFree(cx, cz)) continue;
                        x = cx;
                        z = cz;
                        return true;
                    }
                }
            }
            return false;
        }

        void OnDestroyed(Structure s)
        {
            Trap trap = s as Trap;
            if (trap != null && board != null && board.trap != null && board.InBounds(trap.cellX, trap.cellZ))
                board.trap[board.Index(trap.cellX, trap.cellZ)] = 0;
            if (s != null) s.gameObject.SetActive(false);
            if (GameRoot.I != null && s != null && GameRoot.I.selected == s) GameRoot.I.selected = null;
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

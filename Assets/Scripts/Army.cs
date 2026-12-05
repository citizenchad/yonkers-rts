using System.Collections.Generic;
using UnityEngine;

namespace Yonkers
{
    public class Soldier : MonoBehaviour
    {
        public UnitKind kind;
        public Health health;
        public float range;
        public float damage;
        public float interval;
        public float cooldown;
        public float retarget;
        public float speed = 3f;
        public float leash = 12f;
        public float dust;
        public Vector3 hold;
        public Vector3 aidPoint;
        public bool flying;
        public float fuel;
        public float fuelMax;
        public int flight;
        public ZombieAgent target;
        public Army army;

        public void Tick(float dt)
        {
            if (health == null || health.current <= 0f || army == null) return;
            if (flying)
            {
                TickFlight(dt);
                return;
            }
            if (army.horde == null) return;
            cooldown -= dt;
            retarget -= dt;
            if (retarget <= 0f)
            {
                retarget = 0.2f;
                if (kind == UnitKind.Support) PickAid();
                else target = army.horde.FindNearest(hold, leash);
            }

            if (kind == UnitKind.Support)
            {
                Help(dt);
                float dist = Flat(aidPoint, transform.position);
                if (dist > 4.2f) Steer(dt, aidPoint);
                return;
            }

            if (target != null && target.dead) target = null;
            if (target != null)
            {
                Vector3 aim = target.transform.position - transform.position;
                aim.y = 0f;
                float dist = aim.magnitude;
                if (dist <= range)
                {
                    if (aim.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(aim);
                    Fire();
                }
                else Steer(dt, ClampLeash(target.transform.position));
            }
            else if (Flat(hold, transform.position) > 0.35f)
            {
                Steer(dt, hold);
            }
        }

        void PickAid()
        {
            aidPoint = hold;
            if (army.defenses != null)
            {
                Structure hurt = army.defenses.MostDamaged(hold, leash);
                if (hurt != null)
                {
                    aidPoint = hurt.transform.position;
                    aidPoint.y = 0f;
                    return;
                }
            }
            Soldier ally = army.MostDamaged(hold, leash, this);
            if (ally != null) aidPoint = ally.transform.position;
        }

        void Help(float dt)
        {
            if (army.defenses != null)
            {
                Structure hurt = army.defenses.MostDamaged(transform.position, 4.6f);
                if (hurt != null) hurt.health.Heal(20f * dt);
            }
            Soldier ally = army.MostDamaged(transform.position, 4.6f, this);
            if (ally != null) ally.health.Heal(14f * dt);
            if (cooldown > 0f) return;
            cooldown = interval;
            army.horde.SlowRadius(transform.position, 3.6f, 0.45f);
            if (GameRoot.I != null && GameRoot.I.fx != null)
                GameRoot.I.fx.Puff(transform.position + Vector3.up, new Color(0.6f, 0.75f, 0.4f, 0.45f));
        }

        void Fire()
        {
            if (cooldown > 0f || target == null) return;
            cooldown = interval;
            float mul = FactionCatalog.UsesGunnery(kind) && GameRoot.I != null ? GameRoot.I.damageMul : 1f;
            if (FactionCatalog.Splashes(kind))
            {
                float radius = kind == UnitKind.Artillery ? 1.4f : 1.7f;
                army.horde.DamageRadius(target.transform.position, radius, damage * mul);
                if (GameRoot.I != null && GameRoot.I.fx != null)
                    GameRoot.I.fx.Explosion(target.transform.position);
            }
            else target.Hit(damage * mul);
            if (GameRoot.I != null && GameRoot.I.fx != null)
            {
                float muzzleY = flying ? 0.2f : 1.1f;
                Vector3 muzzle = transform.position + transform.forward * 0.6f + Vector3.up * muzzleY;
                GameRoot.I.fx.Tracer(muzzle, target.transform.position + Vector3.up * 0.8f);
            }
        }

        Vector3 ClampLeash(Vector3 dest)
        {
            Vector3 delta = dest - hold;
            delta.y = 0f;
            float mag = delta.magnitude;
            if (mag > leash && mag > 0.001f) dest = hold + delta / mag * leash;
            dest.y = 0f;
            return dest;
        }

        void Steer(float dt, Vector3 dest)
        {
            Vector3 pos = transform.position;
            Vector3 wish = dest - pos;
            wish.y = 0f;
            float dist = wish.magnitude;
            if (dist < 0.18f) return;
            wish /= dist;
            wish += army.PushFrom(this) * 2.2f;
            wish.y = 0f;
            if (wish.sqrMagnitude < 0.0001f) return;
            dust -= dt;
            if (dust <= 0f && GameRoot.I != null && GameRoot.I.fx != null)
            {
                dust = 0.4f;
                GameRoot.I.fx.Puff(transform.position, new Color(0.48f, 0.38f, 0.24f, 0.4f));
            }
            wish.Normalize();
            transform.rotation = Quaternion.LookRotation(wish);
            float step = Mathf.Min(speed * dt, dist);
            if (Step(pos, wish, step)) return;
            Vector3 side = new Vector3(-wish.z, 0f, wish.x);
            if (Step(pos, side, step)) return;
            Step(pos, -side, step);
        }

        bool Step(Vector3 pos, Vector3 dir, float step)
        {
            if (army.board == null) return false;
            Vector3 next = pos + dir * step;
            int nx, nz;
            int ox, oz;
            if (!army.board.WorldToCell(pos, out ox, out oz)) return false;
            if (!army.board.WorldToCell(next, out nx, out nz)) return false;
            if (!flying && !army.board.CanStep(ox, oz, nx, nz)) return false;
            next.y = army.board.SurfaceY(nx, nz) + (flying ? 3.4f : 0f);
            transform.position = next;
            return true;
        }

        void TickFlight(float dt)
        {
            float ground = GroundY();
            float cruise = ground + FactionCatalog.Cruise(kind);
            if (flight == 4)
            {
                fuel = Mathf.Min(fuelMax, fuel + dt * fuelMax * 0.5f);
                Vector3 pad = hold;
                pad.y = ground + 0.12f;
                transform.position = Vector3.MoveTowards(transform.position, pad, speed * dt);
                transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
                if (fuel >= fuelMax - 0.05f)
                {
                    fuel = fuelMax;
                    flight = 1;
                }
                return;
            }

            fuel -= dt;
            if (fuel < 0f) fuel = 0f;
            if (flight != 3 && fuel <= ReturnFuel()) flight = 3;

            if (flight <= 1)
            {
                Vector3 launch = hold + transform.forward * 12f;
                Fly(dt, launch, cruise);
                if (transform.position.y >= cruise - 0.3f) flight = 2;
                return;
            }

            if (flight == 3)
            {
                float dist = Flat(hold, transform.position);
                Fly(dt, hold, dist > 5f ? cruise : ground + 0.15f);
                if (dist < 1.5f && transform.position.y <= ground + 0.75f) flight = 4;
                return;
            }

            cooldown -= dt;
            retarget -= dt;
            if (retarget <= 0f && army.horde != null)
            {
                retarget = 0.25f;
                target = army.horde.FindNearest(transform.position, leash);
            }
            if (target != null && target.dead) target = null;
            if (target != null)
            {
                Vector3 aim = target.transform.position - transform.position;
                aim.y = 0f;
                if (aim.magnitude <= range && Vector3.Dot(transform.forward, aim.normalized) > 0.4f) Fire();
                Vector3 run = target.transform.position + transform.forward * 8f;
                Fly(dt, run, cruise);
            }
            else
            {
                float spin = Time.time * 0.65f + hold.x;
                Vector3 orbit = hold + new Vector3(Mathf.Cos(spin) * 8f, 0f, Mathf.Sin(spin) * 8f);
                Fly(dt, orbit, cruise);
            }
        }

        float ReturnFuel()
        {
            return Flat(hold, transform.position) / Mathf.Max(1.5f, speed) + 2.4f;
        }

        float GroundY()
        {
            int x, z;
            if (army.board != null && army.board.WorldToCell(transform.position, out x, out z))
                return army.board.SurfaceY(x, z);
            return hold.y;
        }

        void Fly(float dt, Vector3 dest, float altitude)
        {
            Vector3 pos = transform.position;
            Vector3 flat = dest - pos;
            flat.y = 0f;
            Vector3 prev = transform.forward;
            prev.y = 0f;
            Vector3 dir = flat.sqrMagnitude > 0.04f ? flat.normalized : (prev.sqrMagnitude > 0.01f ? prev.normalized : Vector3.forward);
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            float climb = Mathf.Clamp((altitude - pos.y) * 10f, -20f, 24f);
            float bank = Mathf.Clamp(-Vector3.SignedAngle(prev.sqrMagnitude > 0.01f ? prev : dir, dir, Vector3.up) * 0.45f, -32f, 32f);
            transform.rotation = Quaternion.Euler(climb, yaw, bank);
            Vector3 next = pos + new Vector3(dir.x, 0f, dir.z) * (speed * dt);
            next.y = Mathf.MoveTowards(pos.y, altitude, speed * 0.65f * dt);
            next.x = Mathf.Clamp(next.x, 1.5f, GameConfig.Width - 1.5f);
            next.z = Mathf.Clamp(next.z, 1.5f, GameConfig.Height - 1.5f);
            transform.position = next;
        }

        static float Flat(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }

    public class Army : MonoBehaviour
    {
        public GridBoard board;
        public Horde horde;
        public Defenses defenses;
        readonly List<Soldier> soldiers = new List<Soldier>();
        GameObject holdMark;

        public int Count(UnitKind kind)
        {
            int n = 0;
            for (int i = 0; i < soldiers.Count; i++)
                if (soldiers[i] != null && soldiers[i].kind == kind && soldiers[i].health.current > 0f) n++;
            return n;
        }

        public void Init(GridBoard grid, Horde host, Defenses defense)
        {
            board = grid;
            horde = host;
            defenses = defense;
        }

        public bool CanSpawn(UnitKind kind)
        {
            return Count(kind) < FactionCatalog.Cap(FactionCatalog.Active(), kind);
        }

        public Soldier First(UnitKind kind)
        {
            for (int i = 0; i < soldiers.Count; i++)
            {
                Soldier s = soldiers[i];
                if (s != null && s.kind == kind && s.health != null && s.health.current > 0f) return s;
            }
            return null;
        }

        public bool Any()
        {
            for (int i = 0; i < soldiers.Count; i++)
                if (soldiers[i] != null && soldiers[i].health.current > 0f) return true;
            return false;
        }

        public bool CanHold(int x, int z)
        {
            return board != null && board.WalkableCell(x, z);
        }

        public void SetHold(int x, int z)
        {
            if (!CanHold(x, z)) return;
            Vector3 center = board.Center(x, z);
            center.y = board.SurfaceY(x, z);
            int living = 0;
            for (int i = 0; i < soldiers.Count; i++)
                if (soldiers[i] != null && soldiers[i].health.current > 0f) living++;
            int slot = 0;
            for (int i = 0; i < soldiers.Count; i++)
            {
                Soldier s = soldiers[i];
                if (s == null || s.health.current <= 0f) continue;
                float ang = living <= 1 ? 0f : slot / (float)living * Mathf.PI * 2f;
                float rad = living <= 1 ? 0f : 0.7f + (slot % 4) * 0.18f;
                Vector3 spot = center + new Vector3(Mathf.Cos(ang) * rad, 0f, Mathf.Sin(ang) * rad);
                int hx, hz;
                if (!board.WorldToCell(spot, out hx, out hz) || !board.CanStep(x, z, hx, hz)) spot = center;
                else spot.y = board.SurfaceY(hx, hz);
                s.hold = spot;
                slot++;
            }
            if (holdMark == null)
            {
                holdMark = ProcMesh.Visual(ProcMesh.CubeMesh(), ProcMesh.MakeLit(ArtPalette.Hud, 0f, 0.2f), transform, Vector3.zero, 1f);
                holdMark.name = "Hold";
                holdMark.transform.localScale = new Vector3(0.7f, 0.06f, 0.7f);
            }
            holdMark.transform.position = center + Vector3.up * 0.12f;
            holdMark.SetActive(true);
        }

        public Vector3 PushFrom(Soldier self)
        {
            Vector3 push = Vector3.zero;
            Vector3 p = self.transform.position;
            float selfNeed = self.kind == UnitKind.Tank ? 1.05f : 0.62f;
            for (int i = 0; i < soldiers.Count; i++)
            {
                Soldier s = soldiers[i];
                if (s == null || s == self || s.health.current <= 0f) continue;
                Vector3 delta = p - s.transform.position;
                delta.y = 0f;
                float dist = delta.magnitude;
                float need = selfNeed + (s.kind == UnitKind.Tank ? 0.45f : 0.15f);
                if (dist < need && dist > 0.001f) push += delta / dist * (need - dist);
            }
            return push;
        }

        public bool CellFree(int x, int z)
        {
            if (board == null) return false;
            Vector3 c = board.Center(x, z);
            for (int i = 0; i < soldiers.Count; i++)
            {
                Soldier s = soldiers[i];
                if (s == null || s.health.current <= 0f) continue;
                float dx = s.transform.position.x - c.x;
                float dz = s.transform.position.z - c.z;
                if (dx * dx + dz * dz < 0.45f) return false;
            }
            return true;
        }

        public bool Deploy(UnitKind kind, int x, int z)
        {
            bool fly = FactionCatalog.Flies(kind);
            if (board == null || !CanSpawn(kind)) return false;
            if (!fly && (!board.WalkableCell(x, z) || !CellFree(x, z))) return false;
            if (fly && !board.InBounds(x, z)) return false;
            int faction = FactionCatalog.Active();
            float hp, range, damage, interval, speed, leash, train;
            int cost, cap;
            FactionCatalog.UnitStats(faction, kind, out hp, out range, out damage, out interval, out cost, out speed, out leash, out train, out cap);
            Mesh mesh = MeshFor(kind);
            bool heavy = kind == UnitKind.Tank || kind == UnitKind.Artillery;
            Material mat = ProcMesh.MakeLit(heavy ? FactionCatalog.Dark(faction) : FactionCatalog.Color(faction), 0.2f, 0.25f);
            var go = new GameObject(kind.ToString());
            go.transform.SetParent(transform, false);
            Vector3 pos = board.Center(x, z);
            if (fly)
            {
                pos.x = (x + 0.5f) * GameConfig.Cell;
                pos.z = (z + 0.5f) * GameConfig.Cell;
            }
            pos.y = board.SurfaceY(x, z) + (fly ? 0.2f : 0f);
            if (!fly)
            {
                pos.x += Random.Range(-0.12f, 0.12f);
                pos.z += Random.Range(-0.12f, 0.12f);
            }
            go.transform.position = pos;
            var soldier = go.AddComponent<Soldier>();
            soldier.kind = kind;
            soldier.flying = fly;
            if (fly)
            {
                soldier.fuelMax = FactionCatalog.Fuel(kind);
                soldier.fuel = soldier.fuelMax;
                soldier.flight = 1;
                go.transform.rotation = Quaternion.LookRotation(Vector3.forward);
            }
            soldier.health = go.AddComponent<Health>();
            soldier.health.Init(hp);
            soldier.range = range;
            soldier.damage = damage;
            soldier.interval = interval;
            soldier.speed = speed;
            soldier.leash = leash;
            soldier.hold = pos;
            soldier.aidPoint = pos;
            soldier.army = this;
            ProcMesh.Visual(mesh, mat, go.transform, Vector3.zero, 1f);
            soldiers.Add(soldier);
            return true;
        }

        static Mesh MeshFor(UnitKind kind)
        {
            if (kind == UnitKind.Scout) return ProcMesh.ScoutMesh();
            if (kind == UnitKind.Gunship) return ProcMesh.GunshipMesh();
            if (kind == UnitKind.Fighter) return ProcMesh.FighterMesh();
            if (kind == UnitKind.Artillery) return ProcMesh.ArtilleryMesh();
            if (kind == UnitKind.Tank) return ProcMesh.TankMesh();
            if (kind == UnitKind.Rifle && FactionCatalog.Role(FactionCatalog.Active()) == FactionRole.Ground) return ProcMesh.RifleMeshB();
            if (kind == UnitKind.Rifle) return ProcMesh.RifleMesh();
            return ProcMesh.SupportMesh();
        }

        public void Clear()
        {
            for (int i = 0; i < soldiers.Count; i++)
                if (soldiers[i] != null) Destroy(soldiers[i].gameObject);
            soldiers.Clear();
            if (holdMark != null) holdMark.SetActive(false);
        }

        public Soldier Nearest(Vector3 pos, float reach)
        {
            float best = reach * reach;
            Soldier pick = null;
            for (int i = 0; i < soldiers.Count; i++)
            {
                Soldier s = soldiers[i];
                if (s == null || s.flying || s.health.current <= 0f) continue;
                float dx = s.transform.position.x - pos.x;
                float dz = s.transform.position.z - pos.z;
                float d = dx * dx + dz * dz;
                if (d < best)
                {
                    best = d;
                    pick = s;
                }
            }
            return pick;
        }

        public Soldier MostDamaged(Vector3 pos, float reach, Soldier ignore)
        {
            float best = 2f;
            Soldier pick = null;
            float r2 = reach * reach;
            for (int i = 0; i < soldiers.Count; i++)
            {
                Soldier s = soldiers[i];
                if (s == null || s == ignore || s.health.current <= 0f || s.health.current >= s.health.max) continue;
                float dx = s.transform.position.x - pos.x;
                float dz = s.transform.position.z - pos.z;
                if (dx * dx + dz * dz > r2) continue;
                if (s.health.Fraction < best)
                {
                    best = s.health.Fraction;
                    pick = s;
                }
            }
            return pick;
        }

        void Update()
        {
            if (GameRoot.I == null || GameRoot.I.phase != RunPhase.Combat) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            for (int i = soldiers.Count - 1; i >= 0; i--)
            {
                Soldier s = soldiers[i];
                if (s == null || s.health.current <= 0f)
                {
                    if (s != null)
                    {
                        if (GameRoot.I.fx != null) GameRoot.I.fx.Puff(s.transform.position, ArtPalette.Olive);
                        Destroy(s.gameObject);
                    }
                    soldiers.RemoveAt(i);
                    continue;
                }
                s.Tick(dt);
            }
        }
    }
}

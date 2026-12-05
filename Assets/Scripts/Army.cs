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
        public ZombieAgent target;
        public Army army;

        public void Tick(float dt)
        {
            if (health == null || health.current <= 0f || army == null || army.horde == null) return;
            cooldown -= dt;
            retarget -= dt;
            if (kind == UnitKind.Support)
            {
                if (army.defenses != null)
                {
                    Structure hurt = army.defenses.MostDamaged(transform.position, 4.6f);
                    if (hurt != null) hurt.health.Heal(20f * dt);
                }
                Soldier ally = army.MostDamaged(transform.position, 4.6f, this);
                if (ally != null) ally.health.Heal(14f * dt);
                if (cooldown <= 0f)
                {
                    cooldown = interval;
                    army.horde.SlowRadius(transform.position, 3.6f, 0.45f);
                    if (GameRoot.I != null && GameRoot.I.fx != null)
                        GameRoot.I.fx.Puff(transform.position + Vector3.up, new Color(0.6f, 0.75f, 0.4f, 0.45f));
                }
                return;
            }

            if (retarget <= 0f || target == null || target.dead)
            {
                retarget = 0.15f;
                target = army.horde.FindNearest(transform.position, range);
            }
            if (target == null) return;
            Vector3 aim = target.transform.position - transform.position;
            aim.y = 0f;
            if (aim.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(aim);
            float dx = aim.x;
            float dz = aim.z;
            if (dx * dx + dz * dz > range * range) return;
            if (cooldown > 0f) return;
            cooldown = interval;
            float mul = kind == UnitKind.Rifle && GameRoot.I != null ? GameRoot.I.damageMul : 1f;
            if (kind == UnitKind.Tank)
            {
                army.horde.DamageRadius(target.transform.position, 1.7f, damage);
                if (GameRoot.I != null && GameRoot.I.fx != null)
                    GameRoot.I.fx.Explosion(target.transform.position);
            }
            else
            {
                target.Hit(damage * mul);
            }
            if (GameRoot.I != null && GameRoot.I.fx != null)
            {
                Vector3 muzzle = transform.position + transform.forward * 0.6f + Vector3.up * 1.1f;
                GameRoot.I.fx.Tracer(muzzle, target.transform.position + Vector3.up * 0.8f);
            }
        }
    }

    public class Army : MonoBehaviour
    {
        public GridBoard board;
        public Horde horde;
        public Defenses defenses;
        readonly List<Soldier> soldiers = new List<Soldier>();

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
            if (kind == UnitKind.Tank) return Count(kind) < 6;
            if (kind == UnitKind.Support) return Count(kind) < 6;
            return Count(kind) < 24;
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

        public bool Spawn(UnitKind kind, int x, int z)
        {
            if (board == null || !board.InBuildZone(x, z) || !CellFree(x, z) || !CanSpawn(kind)) return false;
            float hp, range, damage, interval;
            int cost;
            GameConfig.UnitStats(kind, out hp, out range, out damage, out interval, out cost);
            Mesh mesh = ProcMesh.RifleMesh();
            Material mat = ProcMesh.Olive();
            float y = 0f;
            if (kind == UnitKind.Tank) { mesh = ProcMesh.TankMesh(); mat = ProcMesh.OliveDark(); }
            else if (kind == UnitKind.Support) mesh = ProcMesh.SupportMesh();
            var go = new GameObject(kind.ToString());
            go.transform.SetParent(transform, false);
            Vector3 pos = board.Center(x, z);
            pos.x += Random.Range(-0.15f, 0.15f);
            pos.z += Random.Range(-0.15f, 0.15f);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            var soldier = go.AddComponent<Soldier>();
            soldier.kind = kind;
            soldier.health = go.AddComponent<Health>();
            soldier.health.Init(hp);
            soldier.range = range;
            soldier.damage = damage;
            soldier.interval = interval;
            soldier.army = this;
            ProcMesh.Visual(mesh, mat, go.transform, new Vector3(0f, y, 0f), 1f);
            soldiers.Add(soldier);
            return true;
        }

        public void Clear()
        {
            for (int i = 0; i < soldiers.Count; i++)
                if (soldiers[i] != null) Destroy(soldiers[i].gameObject);
            soldiers.Clear();
        }

        public Soldier Nearest(Vector3 pos, float reach)
        {
            float best = reach * reach;
            Soldier pick = null;
            for (int i = 0; i < soldiers.Count; i++)
            {
                Soldier s = soldiers[i];
                if (s == null || s.health.current <= 0f) continue;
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

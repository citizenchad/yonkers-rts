using System.Collections.Generic;
using UnityEngine;

namespace Yonkers
{
    public class ZombieAgent : MonoBehaviour
    {
        public ZombieKind kind;
        public float hp;
        public float speed;
        public float dps;
        public bool dead;
        public float phase;
        public float flash;
        public float slowUntil;
        public Color baseColor;
        public Transform visual;
        public Renderer rend;
        public MeshFilter filter;
        public MaterialPropertyBlock block;
        public Horde horde;
        public bool bitePose;

        public void Activate(Vector3 pos, ZombieKind next, int wave)
        {
            kind = next;
            dead = false;
            flash = 0f;
            slowUntil = 0f;
            phase = Random.value * 10f;
            transform.position = pos;
            float scale = 1f;
            if (kind == ZombieKind.Runner)
            {
                hp = 16f;
                speed = 3.15f;
                dps = 8f;
                baseColor = new Color(0.78f, 0.86f, 0.38f);
                scale = 0.9f;
            }
            else if (kind == ZombieKind.Brute)
            {
                hp = 86f;
                speed = 1.25f;
                dps = 18f;
                baseColor = ArtPalette.ZombieDark;
                scale = 1.4f;
            }
            else
            {
                hp = GameConfig.ZombieHp;
                speed = GameConfig.ZombieSpeed;
                dps = GameConfig.ZombieDps;
                baseColor = Color.Lerp(ArtPalette.Zombie, ArtPalette.ZombieDark, Random.value * 0.35f);
                scale = Random.Range(0.92f, 1.08f);
            }
            if (wave > 2) hp *= 1f + (wave - 2) * 0.08f;
            if (wave > 3) speed *= Mathf.Min(1.35f, 1f + (wave - 3) * 0.03f);
            transform.localScale = Vector3.one * scale;
            if (filter != null)
            {
                Mesh mesh = ProcMesh.ZombieMesh();
                if (kind == ZombieKind.Runner) mesh = ProcMesh.RunnerMesh();
                else if (kind == ZombieKind.Brute) mesh = ProcMesh.BruteMesh();
                else if (Random.value > 0.5f) mesh = ProcMesh.ZombieMeshB();
                filter.sharedMesh = mesh;
            }
            gameObject.SetActive(true);
            Paint();
        }

        public void Hit(float amount)
        {
            if (dead) return;
            hp -= amount;
            flash = 0.08f;
            if (hp <= 0f) dead = true;
        }

        public void Slow(float seconds)
        {
            slowUntil = Mathf.Max(slowUntil, Time.time + seconds);
        }

        public void Tick(float dt)
        {
            if (dead || horde == null) return;
            flash = Mathf.Max(0f, flash - dt);
            bitePose = false;
            Paint();
            Vector3 pos = transform.position;
            Soldier biteUnit = horde.army != null ? horde.army.Nearest(pos, 0.72f) : null;
            if (biteUnit != null)
            {
                biteUnit.health.Damage(dps * dt);
                Face(biteUnit.transform.position);
                bitePose = true;
                Bob();
                return;
            }
            Structure bite = horde.defenses != null ? horde.defenses.Nearest(pos, GameConfig.BiteReach) : null;
            if (bite != null)
            {
                bite.health.Damage(dps * dt);
                Face(bite.transform.position);
                bitePose = true;
                Bob();
                return;
            }

            int cx, cz;
            horde.board.WorldToCell(pos, out cx, out cz);
            cx = Mathf.Clamp(cx, 0, GameConfig.Width - 1);
            cz = Mathf.Clamp(cz, 0, GameConfig.Height - 1);
            Vector3 wish = horde.flow.Sample(horde.board, cx, cz) + Separation(cx, cz) * 2.5f;
            if (wish.sqrMagnitude > 0.0001f)
            {
                wish.Normalize();
                transform.rotation = Quaternion.LookRotation(wish);
            }
            float mul = Time.time < slowUntil ? 0.5f : 1f;
            if (horde.board.surface != null && horde.board.surface[horde.board.Index(cx, cz)] == GridBoard.SurfaceDitch)
                mul *= 0.45f;
            if (horde.board.trap != null)
            {
                byte trap = horde.board.trap[horde.board.Index(cx, cz)];
                if (trap == 2) mul *= 0.4f;
                else if (trap == 1 && horde.defenses != null) horde.defenses.BlowMine(cx, cz);
            }
            Vector3 next = pos + wish * speed * mul * dt;
            int nx, nz;
            bool inside = horde.board.WorldToCell(next, out nx, out nz);
            if (!inside || !horde.board.CanStep(cx, cz, nx, nz))
            {
                Vector3 slideX = new Vector3(next.x, pos.y, pos.z);
                Vector3 slideZ = new Vector3(pos.x, pos.y, next.z);
                int sx, sz;
                if (horde.board.WorldToCell(slideX, out sx, out sz) && horde.board.CanStep(cx, cz, sx, sz)) next = slideX;
                else if (horde.board.WorldToCell(slideZ, out sx, out sz) && horde.board.CanStep(cx, cz, sx, sz)) next = slideZ;
                else next = pos;
            }
            int fx, fz;
            if (horde.board.WorldToCell(next, out fx, out fz)) next.y = horde.board.SurfaceY(fx, fz);
            transform.position = next;
            Bob();
        }

        Vector3 Separation(int cx, int cz)
        {
            Vector3 push = Vector3.zero;
            for (int dz = -1; dz <= 1; dz++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int x = cx + dx;
                    int z = cz + dz;
                    if (!horde.board.InBounds(x, z)) continue;
                    List<ZombieAgent> bucket = horde.buckets[horde.board.Index(x, z)];
                    for (int i = 0; i < bucket.Count; i++)
                    {
                        ZombieAgent other = bucket[i];
                        if (other == this || other.dead) continue;
                        Vector3 delta = transform.position - other.transform.position;
                        delta.y = 0f;
                        float dist = delta.magnitude;
                        float need = 0.52f * (transform.localScale.x + other.transform.localScale.x) * 0.5f;
                        if (dist < need && dist > 0.0001f)
                            push += delta / dist * (need - dist);
                    }
                }
            }
            return push;
        }

        void Face(Vector3 target)
        {
            Vector3 flat = target - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(flat);
        }

        void Bob()
        {
            if (visual == null) return;
            float step = Mathf.Abs(Mathf.Sin(Time.time * 9f + phase));
            bool biting = bitePose;
            visual.localPosition = new Vector3(0f, step * 0.12f, biting ? 0.18f : 0f);
            visual.localRotation = Quaternion.Euler(biting ? 28f : 12f, 0f, Mathf.Sin(Time.time * 5f + phase) * 8f);
        }

        void Paint()
        {
            if (rend == null || block == null) return;
            Color color = flash > 0f ? Color.Lerp(baseColor, Color.white, 0.75f) : baseColor;
            block.SetColor("_Color", color);
            rend.SetPropertyBlock(block);
        }
    }

    public class Horde : MonoBehaviour
    {
        public GridBoard board;
        public FlowField flow;
        public Defenses defenses;
        public Army army;
        public List<ZombieAgent>[] buckets;
        readonly List<ZombieAgent> active = new List<ZombieAgent>(160);
        readonly List<ZombieAgent> pool = new List<ZombieAgent>(220);
        public int wave;
        public bool spawning;
        public bool waiting;
        public bool allSpawned;
        int spawned;
        float timer;
        float spawnAcc;

        public int Alive { get { return active.Count; } }
        public bool IsWaiting { get { return waiting && !allSpawned; } }

        public bool PaysIncome
        {
            get { return waiting && !allSpawned && (wave > 0 || timer < GameConfig.WaveDelay(0)); }
        }

        public int Inbound
        {
            get
            {
                if (!spawning) return 0;
                return GameConfig.WaveCount(wave) - spawned;
            }
        }

        public int DisplayWave
        {
            get { return wave + 1; }
        }

        public int WavesStarted
        {
            get
            {
                if (spawning) return wave + 1;
                return wave;
            }
        }

        public float TimeUntilNext
        {
            get
            {
                if (!waiting || wave <= 0) return 0f;
                return Mathf.Max(0f, GameConfig.WaveDelay(wave) - timer);
            }
        }

        public void CallNext()
        {
            if (!waiting || allSpawned) return;
            waiting = false;
            spawning = true;
            spawned = 0;
            spawnAcc = 0f;
            if (GameRoot.I != null && GameRoot.I.hud != null)
                GameRoot.I.hud.Banner("WAVE " + (wave + 1).ToString("00"));
        }

        public void Init(GridBoard grid, FlowField field, Defenses defense, Army soldiers)
        {
            board = grid;
            flow = field;
            defenses = defense;
            army = soldiers;
            buckets = new List<ZombieAgent>[board.CellCount];
            for (int i = 0; i < buckets.Length; i++) buckets[i] = new List<ZombieAgent>(4);
            for (int i = 0; i < 200; i++) pool.Add(NewAgent());
        }

        public void Begin()
        {
            Clear();
            wave = 0;
            spawning = false;
            waiting = true;
            allSpawned = false;
            spawned = 0;
            timer = 0f;
            spawnAcc = 0f;
        }

        public void Clear()
        {
            for (int i = active.Count - 1; i >= 0; i--) Return(active[i]);
            active.Clear();
        }

        public void ApplyFog(FogGrid fog)
        {
            if (fog == null) return;
            for (int i = 0; i < active.Count; i++)
            {
                ZombieAgent z = active[i];
                if (z == null || z.rend == null || z.dead) continue;
                int x, zz;
                if (!board.WorldToCell(z.transform.position, out x, out zz)) continue;
                bool show = fog.Visible(x, zz);
                if (z.rend.enabled != show) z.rend.enabled = show;
            }
        }

        public ZombieAgent FindNearest(Vector3 pos, float range)
        {
            float best = range * range;
            ZombieAgent pick = null;
            for (int i = 0; i < active.Count; i++)
            {
                ZombieAgent z = active[i];
                if (z.dead) continue;
                float dx = z.transform.position.x - pos.x;
                float dz = z.transform.position.z - pos.z;
                float d = dx * dx + dz * dz;
                if (d < best)
                {
                    best = d;
                    pick = z;
                }
            }
            return pick;
        }

        public void DamageRadius(Vector3 pos, float radius, float amount)
        {
            float r2 = radius * radius;
            for (int i = 0; i < active.Count; i++)
            {
                ZombieAgent z = active[i];
                if (z.dead) continue;
                float dx = z.transform.position.x - pos.x;
                float dz = z.transform.position.z - pos.z;
                if (dx * dx + dz * dz <= r2) z.Hit(amount);
            }
        }

        public void SlowRadius(Vector3 pos, float radius, float seconds)
        {
            float r2 = radius * radius;
            for (int i = 0; i < active.Count; i++)
            {
                ZombieAgent z = active[i];
                if (z.dead) continue;
                float dx = z.transform.position.x - pos.x;
                float dz = z.transform.position.z - pos.z;
                if (dx * dx + dz * dz <= r2) z.Slow(seconds);
            }
        }

        void Update()
        {
            if (GameRoot.I == null || GameRoot.I.phase != RunPhase.Combat) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (waiting && Input.GetKeyDown(KeyCode.Space)) CallNext();
            if (waiting)
            {
                timer += dt;
                if (wave > 0 && timer >= GameConfig.WaveDelay(wave))
                {
                    waiting = false;
                    spawning = true;
                    spawned = 0;
                    spawnAcc = 0f;
                    if (GameRoot.I.hud != null) GameRoot.I.hud.Banner("WAVE " + (wave + 1).ToString("00"));
                }
            }
            else if (spawning)
            {
                int count = GameConfig.WaveCount(wave);
                float interval = GameConfig.WaveWindow(wave) / count;
                spawnAcc += dt;
                while (spawned < count && spawnAcc >= interval)
                {
                    spawnAcc -= interval;
                    SpawnOne(wave);
                    spawned++;
                }
                if (spawned >= count)
                {
                    spawning = false;
                    wave++;
                    waiting = true;
                    timer = 0f;
                }
            }

            for (int i = 0; i < buckets.Length; i++) buckets[i].Clear();
            for (int i = 0; i < active.Count; i++)
            {
                ZombieAgent z = active[i];
                if (z.dead) continue;
                int x, zz;
                board.WorldToCell(z.transform.position, out x, out zz);
                if (!board.InBounds(x, zz)) continue;
                buckets[board.Index(x, zz)].Add(z);
            }
            for (int i = 0; i < active.Count; i++)
                if (!active[i].dead) active[i].Tick(dt);
        }

        void LateUpdate()
        {
            if (GameRoot.I == null || GameRoot.I.phase != RunPhase.Combat) return;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                ZombieAgent z = active[i];
                if (!z.dead) continue;
                active.RemoveAt(i);
                GameRoot.I.RegisterKill();
                if (GameRoot.I.fx != null)
                {
                    if (z.kind == ZombieKind.Brute) GameRoot.I.fx.Explosion(z.transform.position);
                    else GameRoot.I.fx.Puff(z.transform.position, z.baseColor);
                }
                Return(z);
            }
        }

        void SpawnOne(int waveIndex)
        {
            int x = 1;
            int z = 1;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                int side = Random.Range(0, 4);
                if (side == 0) { x = Random.Range(1, GameConfig.Width - 1); z = 1; }
                else if (side == 1) { x = Random.Range(1, GameConfig.Width - 1); z = GameConfig.Height - 2; }
                else if (side == 2) { x = 1; z = Random.Range(1, GameConfig.Height - 1); }
                else { x = GameConfig.Width - 2; z = Random.Range(1, GameConfig.Height - 1); }
                if (board.WalkableCell(x, z)) break;
            }
            Vector3 pos = board.Center(x, z);
            pos.y = board.SurfaceY(x, z);
            pos.x += Random.Range(-0.2f, 0.2f);
            pos.z += Random.Range(-0.2f, 0.2f);
            ZombieKind kind = ZombieKind.Walker;
            float roll = Random.value;
            float brute = Mathf.Clamp(waveIndex * 0.04f, 0f, 0.3f);
            float runner = Mathf.Clamp(0.08f + waveIndex * 0.03f, 0f, 0.42f);
            if (roll < brute) kind = ZombieKind.Brute;
            else if (roll < brute + runner) kind = ZombieKind.Runner;
            ZombieAgent agent = pool.Count > 0 ? pool[pool.Count - 1] : NewAgent();
            if (pool.Count > 0) pool.RemoveAt(pool.Count - 1);
            agent.Activate(pos, kind, waveIndex);
            active.Add(agent);
        }

        ZombieAgent NewAgent()
        {
            var go = new GameObject("Zombie");
            go.transform.SetParent(transform, false);
            var agent = go.AddComponent<ZombieAgent>();
            agent.horde = this;
            var visual = ProcMesh.Visual(ProcMesh.ZombieMesh(), ProcMesh.ZombieMat(), go.transform, Vector3.zero, 1f);
            agent.visual = visual.transform;
            agent.rend = visual.GetComponent<Renderer>();
            agent.filter = visual.GetComponent<MeshFilter>();
            agent.block = new MaterialPropertyBlock();
            go.SetActive(false);
            return agent;
        }

        void Return(ZombieAgent agent)
        {
            agent.gameObject.SetActive(false);
            pool.Add(agent);
        }
    }
}

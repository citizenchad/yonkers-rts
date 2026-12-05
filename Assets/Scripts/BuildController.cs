using UnityEngine;

namespace Yonkers
{
    public class BuildController : MonoBehaviour
    {
        public GridBoard board;
        public Defenses defenses;
        public Army army;
        public BuildMode mode;
        GameObject ghost;
        LineRenderer ring;
        bool dragging;
        int dragX;
        int dragZ;

        public void Init(GridBoard grid, Defenses defense, Army soldiers)
        {
            board = grid;
            defenses = defense;
            army = soldiers;
            ghost = ProcMesh.Visual(ProcMesh.CubeMesh(), ProcMesh.MakeLit(new Color(0.6f, 0.8f, 0.35f, 0.35f), 0f, 0.1f), transform, Vector3.zero, 1f);
            var mat = ghost.GetComponent<Renderer>().material;
            SetTransparent(mat);
            ghost.SetActive(false);
            var ringGo = new GameObject("Range");
            ringGo.transform.SetParent(transform, false);
            ring = ringGo.AddComponent<LineRenderer>();
            ring.positionCount = 48;
            ring.loop = true;
            ring.startWidth = 0.05f;
            ring.endWidth = 0.05f;
            ring.material = new Material(Shader.Find("Sprites/Default"));
            ring.startColor = ArtPalette.Hud;
            ring.endColor = ArtPalette.Hud;
            ring.enabled = false;
        }

        void Update()
        {
            if (GameRoot.I == null || GameRoot.I.phase != RunPhase.Combat)
            {
                dragging = false;
                if (ghost != null) ghost.SetActive(false);
                if (ring != null) ring.enabled = false;
                return;
            }

            if (Input.GetKeyDown(KeyCode.Q)) mode = BuildMode.Wall;
            if (Input.GetKeyDown(KeyCode.E)) mode = BuildMode.Turret;
            if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) mode = BuildMode.Cannon;
            if (Input.GetKeyDown(KeyCode.H)) mode = BuildMode.Hold;
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) mode = BuildMode.Rifle;
            if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) mode = BuildMode.Tank;
            if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) mode = BuildMode.Support;
            if (Input.GetKeyDown(KeyCode.R)) mode = BuildMode.Raise;
            if (Input.GetKeyDown(KeyCode.T)) mode = BuildMode.Lower;
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
            {
                mode = BuildMode.None;
                dragging = false;
            }

            int x, z;
            bool hit = CursorCell(out x, out z);
            bool overHud = HudOverlay.BlocksWorld(GuiMouse());
            if (Input.GetKeyDown(KeyCode.X) && hit && !overHud)
            {
                int refund;
                if (defenses.TrySell(x, z, out refund)) GameRoot.I.supplies += refund;
            }

            if (mode == BuildMode.None || !hit)
            {
                ghost.SetActive(false);
                ring.enabled = false;
                if (Input.GetMouseButtonUp(0)) dragging = false;
                return;
            }

            bool ok = CanUse(x, z);
            ShowGhost(x, z, ok);
            ShowRing(x, z);

            if (mode == BuildMode.Wall)
            {
                if (Input.GetMouseButtonDown(0) && !overHud)
                {
                    dragging = true;
                    dragX = x;
                    dragZ = z;
                }
                if (Input.GetMouseButtonUp(0) && dragging)
                {
                    if (!overHud) PlaceLine(dragX, dragZ, x, z);
                    dragging = false;
                }
            }
            else if (Input.GetMouseButtonDown(0) && !overHud && ok)
            {
                TryPlace(x, z);
            }
        }

        bool CanUse(int x, int z)
        {
            if (mode == BuildMode.Hold) return army.CanHold(x, z) && army.Any();
            if (mode == BuildMode.Raise || mode == BuildMode.Lower) return CanShape(x, z);
            if (mode == BuildMode.Wall || mode == BuildMode.Turret || mode == BuildMode.Cannon) return defenses.CanOccupy(x, z);
            if (!board.InBuildZone(x, z) || defenses.At(x, z) != null || !army.CellFree(x, z)) return false;
            if (mode == BuildMode.Rifle) return army.CanSpawn(UnitKind.Rifle);
            if (mode == BuildMode.Tank) return army.CanSpawn(UnitKind.Tank);
            if (mode == BuildMode.Support) return army.CanSpawn(UnitKind.Support);
            return false;
        }

        bool CanShape(int x, int z)
        {
            if (!board.InBounds(x, z) || board.IsCommand(x, z)) return false;
            if (defenses.At(x, z) != null || !army.CellFree(x, z)) return false;
            if (mode == BuildMode.Lower && (board.IsWater(x, z) || board.CellHeight(x, z) <= 0)) return false;
            if (mode == BuildMode.Raise && !board.IsWater(x, z) && board.CellHeight(x, z) >= GameConfig.MaxHeight) return false;
            return true;
        }

        void TryPlace(int x, int z)
        {
            if (mode == BuildMode.Raise || mode == BuildMode.Lower)
            {
                bool changed = mode == BuildMode.Raise ? board.Raise(x, z) : board.Lower(x, z);
                if (!changed || GameRoot.I == null) return;
                if (GameRoot.I.terrain != null) GameRoot.I.terrain.Rebuild(board);
                GameRoot.I.RefreshFlow();
                return;
            }
            if (mode == BuildMode.Hold)
            {
                army.SetHold(x, z);
                return;
            }
            if (mode == BuildMode.Turret)
            {
                if (GameRoot.I.supplies < GameConfig.TurretCost) return;
                if (!defenses.PlaceTurret(x, z)) return;
                GameRoot.I.supplies -= GameConfig.TurretCost;
                return;
            }
            if (mode == BuildMode.Cannon)
            {
                if (GameRoot.I.supplies < GameConfig.CannonCost) return;
                if (!defenses.PlaceCannon(x, z)) return;
                GameRoot.I.supplies -= GameConfig.CannonCost;
                return;
            }
            UnitKind kind = mode == BuildMode.Tank ? UnitKind.Tank : mode == BuildMode.Support ? UnitKind.Support : UnitKind.Rifle;
            float hp, range, damage, interval;
            int cost;
            GameConfig.UnitStats(kind, out hp, out range, out damage, out interval, out cost);
            if (GameRoot.I.supplies < cost) return;
            if (!army.Spawn(kind, x, z)) return;
            GameRoot.I.supplies -= cost;
        }

        void PlaceLine(int x0, int z0, int x1, int z1)
        {
            if (Mathf.Abs(x1 - x0) < Mathf.Abs(z1 - z0)) x1 = x0;
            else z1 = z0;
            int stepX = x0 == x1 ? 0 : (x1 > x0 ? 1 : -1);
            int stepZ = z0 == z1 ? 0 : (z1 > z0 ? 1 : -1);
            int x = x0;
            int z = z0;
            for (int n = 0; n < 24; n++)
            {
                if (defenses.CanOccupy(x, z) && GameRoot.I.supplies >= GameConfig.WallCost && defenses.WallCount < 70)
                {
                    if (defenses.PlaceWall(x, z, false)) GameRoot.I.supplies -= GameConfig.WallCost;
                }
                if (x == x1 && z == z1) break;
                x += stepX;
                z += stepZ;
            }
        }

        void ShowGhost(int x, int z, bool ok)
        {
            ghost.SetActive(true);
            Vector3 pos = board.Center(x, z);
            pos.y = board.SurfaceY(x, z) + 0.45f;
            ghost.transform.position = pos;
            if (mode == BuildMode.Tank) ghost.transform.localScale = new Vector3(1.2f, 0.7f, 1.6f);
            else if (mode == BuildMode.Cannon) ghost.transform.localScale = new Vector3(1.15f, 0.55f, 1.35f);
            else if (mode == BuildMode.Hold) ghost.transform.localScale = new Vector3(0.85f, 0.08f, 0.85f);
            else ghost.transform.localScale = Vector3.one * 0.9f;
            var rend = ghost.GetComponent<Renderer>();
            rend.material.color = ok ? new Color(0.55f, 0.8f, 0.3f, 0.4f) : new Color(0.85f, 0.25f, 0.2f, 0.4f);
        }

        void ShowRing(int x, int z)
        {
            float radius = 0f;
            if (mode == BuildMode.Turret) radius = GameConfig.TurretRange;
            else if (mode == BuildMode.Cannon) radius = GameConfig.CannonRange;
            else if (mode == BuildMode.Hold) radius = 13f;
            else if (mode == BuildMode.Rifle) radius = 8.5f;
            else if (mode == BuildMode.Tank) radius = 12f;
            else if (mode == BuildMode.Support) radius = 4.6f;
            ring.enabled = radius > 0f;
            if (radius <= 0f) return;
            Vector3 c = board.Center(x, z);
            c.y = board.SurfaceY(x, z) + 0.08f;
            for (int i = 0; i < 48; i++)
            {
                float a = i / 48f * Mathf.PI * 2f;
                ring.SetPosition(i, c + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            }
        }

        bool CursorCell(out int x, out int z)
        {
            x = 0;
            z = 0;
            if (GameRoot.I == null || GameRoot.I.cam == null) return false;
            Ray ray = GameRoot.I.cam.Cam.ScreenPointToRay(Input.mousePosition);
            float dist = 0.4f;
            for (int i = 0; i < 90; i++)
            {
                Vector3 p = ray.GetPoint(dist);
                int cx, cz;
                if (board.WorldToCell(p, out cx, out cz) && p.y <= board.SurfaceY(cx, cz) + 0.2f)
                {
                    x = cx;
                    z = cz;
                    return true;
                }
                dist += 0.7f;
                if (dist > 130f) break;
            }
            float enter;
            if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out enter)) return false;
            return board.WorldToCell(ray.GetPoint(enter), out x, out z);
        }

        static Vector2 GuiMouse()
        {
            return new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
        }

        static void SetTransparent(Material mat)
        {
            if (!mat.HasProperty("_Mode")) return;
            mat.SetFloat("_Mode", 3f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;
        }
    }
}

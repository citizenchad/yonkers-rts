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
        GameObject[] lineGhosts;
        bool boxing;
        Vector2 boxA;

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
            ring.material = ProcMesh.MakeLit(ArtPalette.Hud, 0f, 0.2f);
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

            int faction = FactionCatalog.Active();
            if (Input.GetKeyDown(KeyCode.Q)) mode = BuildMode.Wall;
            if (Input.GetKeyDown(KeyCode.E)) mode = BuildMode.Turret;
            if ((Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) && FactionCatalog.AllowsCannon(faction)) mode = BuildMode.Cannon;
            if (Input.GetKeyDown(KeyCode.U)) mode = BuildMode.Upgrade;
            if (Input.GetKeyDown(KeyCode.B) && FactionCatalog.Allows(faction, ProducerKind.Barracks)) mode = BuildMode.Barracks;
            if (Input.GetKeyDown(KeyCode.Y) && FactionCatalog.Allows(faction, ProducerKind.Airport)) mode = BuildMode.Airport;
            if (Input.GetKeyDown(KeyCode.P) && FactionCatalog.Allows(faction, ProducerKind.Plant)) mode = BuildMode.Plant;
            if (Input.GetKeyDown(KeyCode.H) && army != null) army.SetStance(Stance.Hold);
            if (Input.GetKeyDown(KeyCode.C) && army != null) army.SetStance(Stance.Chase);
            if (Input.GetKeyDown(KeyCode.V) && army != null) army.SetStance(Stance.AttackMove);
            if (Input.GetKeyDown(KeyCode.R)) mode = BuildMode.Raise;
            if (Input.GetKeyDown(KeyCode.T)) mode = BuildMode.Lower;
            if (Input.GetKeyDown(KeyCode.G)) mode = BuildMode.Clear;
            if (Input.GetKeyDown(KeyCode.J)) mode = BuildMode.Ditch;
            if (Input.GetKeyDown(KeyCode.N)) mode = BuildMode.Mine;
            if (Input.GetKeyDown(KeyCode.M)) mode = BuildMode.Slow;
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) QueueHotkey(0);
            if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) QueueHotkey(1);
            if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) QueueHotkey(2);
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                mode = BuildMode.None;
                dragging = false;
                boxing = false;
                if (army != null) army.ClearSelection();
                if (GameRoot.I != null) GameRoot.I.selected = null;
            }
            int x, z;
            bool hit = CursorCell(out x, out z);
            bool overHud = HudOverlay.BlocksWorld(GuiMouse());
            if (Input.GetMouseButtonDown(1))
            {
                if (mode != BuildMode.None)
                {
                    mode = BuildMode.None;
                    dragging = false;
                }
                else if (hit && !overHud && army != null && army.SelectedCount() > 0)
                    army.OrderSelected(x, z);
                else if (GameRoot.I != null)
                    GameRoot.I.selected = null;
            }
            if (Input.GetKeyDown(KeyCode.X) && hit && !overHud)
            {
                int refund;
                if (defenses.TrySell(x, z, out refund)) GameRoot.I.supplies += refund;
            }

            if (Input.GetMouseButtonDown(0) && hit && !overHud && mode != BuildMode.Wall)
            {
                Structure pad = defenses.At(x, z);
                if (pad is CommandPost || (pad != null && pad.producer != ProducerKind.None))
                {
                    GameRoot.I.Select(pad);
                    if (army != null) army.ClearSelection();
                    mode = BuildMode.None;
                    dragging = false;
                    boxing = false;
                    ghost.SetActive(false);
                    if (ring != null) ring.enabled = false;
                    if (GameRoot.I.fx != null) GameRoot.I.fx.Ui();
                    return;
                }
                if (mode == BuildMode.None && army != null)
                {
                    Soldier picked = army.Pick(x, z);
                    if (picked != null)
                    {
                        army.Select(picked, Input.GetKey(KeyCode.LeftShift));
                        if (GameRoot.I != null) GameRoot.I.selected = null;
                        if (GameRoot.I != null && GameRoot.I.fx != null) GameRoot.I.fx.Ui();
                    }
                    else
                    {
                        boxing = true;
                        boxA = Input.mousePosition;
                        if (!Input.GetKey(KeyCode.LeftShift)) army.ClearSelection();
                    }
                }
            }
            if (boxing && Input.GetMouseButtonUp(0))
            {
                Vector2 boxB = Input.mousePosition;
                if ((boxB - boxA).sqrMagnitude > 64f && army != null)
                {
                    float xMin = Mathf.Min(boxA.x, boxB.x);
                    float yMin = Mathf.Min(boxA.y, boxB.y);
                    army.BoxSelect(new Rect(xMin, yMin, Mathf.Abs(boxB.x - boxA.x), Mathf.Abs(boxB.y - boxA.y)), Input.GetKey(KeyCode.LeftShift));
                }
                boxing = false;
            }

            if (mode == BuildMode.None || !hit)
            {
                ghost.SetActive(false);
                ring.enabled = false;
                if (Input.GetMouseButtonUp(0)) dragging = false;
                if (!dragging) HideLine();
                if (mode == BuildMode.None && hit && !overHud && army != null && army.SelectedCount() > 0)
                    army.Preview(x, z);
                else if (army != null) army.HidePreview();
                return;
            }
            if (army != null) army.HidePreview();

            bool ok = CanUse(x, z);
            ShowRing(x, z);

            if (mode == BuildMode.Wall)
            {
                if (Input.GetMouseButtonDown(0) && !overHud)
                {
                    dragging = true;
                    dragX = x;
                    dragZ = z;
                }
                if (dragging)
                {
                    ghost.SetActive(false);
                    ShowWallLine(dragX, dragZ, x, z);
                }
                else ShowGhost(x, z, ok);
                if (Input.GetMouseButtonUp(0) && dragging)
                {
                    if (!overHud) PlaceWallLine(dragX, dragZ, x, z);
                    dragging = false;
                    HideLine();
                }
            }
            else
            {
                HideLine();
                ShowGhost(x, z, ok);
            }
            if (mode != BuildMode.Wall && Input.GetMouseButtonDown(0) && !overHud && ok)
            {
                TryPlace(x, z);
            }
        }

        bool CanUse(int x, int z)
        {
            if (mode == BuildMode.Hold) return army.CanHold(x, z) && army.Any();
            if (mode == BuildMode.Raise || mode == BuildMode.Lower || mode == BuildMode.Clear || mode == BuildMode.Ditch) return CanShape(x, z);
            if (mode == BuildMode.Mine || mode == BuildMode.Slow) return defenses.CanOccupy(x, z);
            if (mode == BuildMode.Upgrade) return CanUpgrade(x, z);
            if (mode == BuildMode.Wall || mode == BuildMode.Turret || mode == BuildMode.Cannon) return defenses.CanOccupy(x, z);
            if (mode == BuildMode.Airport) return defenses.CanPlaceProducer(ProducerKind.Airport, x, z);
            if (mode == BuildMode.Barracks) return defenses.CanPlaceProducer(ProducerKind.Barracks, x, z);
            if (mode == BuildMode.Plant) return defenses.CanPlaceProducer(ProducerKind.Plant, x, z);
            return false;
        }

        bool CanUpgrade(int x, int z)
        {
            Wall wall = defenses.At(x, z) as Wall;
            if (wall == null) return false;
            int faction = FactionCatalog.Active();
            return wall.tier < FactionCatalog.MaxWallTier(faction) && GameRoot.I.supplies >= FactionCatalog.UpgradeCost(faction);
        }

        void QueueHotkey(int slot)
        {
            if (GameRoot.I == null || GameRoot.I.selected == null) return;
            int faction = FactionCatalog.Active();
            ProducerKind producer = GameRoot.I.selected.producer;
            if (producer == ProducerKind.Barracks && slot == 0) GameRoot.I.Enqueue(UnitKind.Rifle);
            else if (producer == ProducerKind.Barracks && slot == 1 && FactionCatalog.Role(faction) == FactionRole.Ground)
                GameRoot.I.Enqueue(UnitKind.Mortar);
            else if (producer == ProducerKind.Barracks && slot == 1 && FactionCatalog.Role(faction) == FactionRole.Balanced)
                GameRoot.I.Enqueue(UnitKind.Engineer);
            else if (producer == ProducerKind.Airport && FactionCatalog.Role(faction) == FactionRole.Air)
            {
                if (slot == 0) GameRoot.I.Enqueue(UnitKind.Scout);
                if (slot == 1) GameRoot.I.Enqueue(UnitKind.Gunship);
                if (slot == 2) GameRoot.I.Enqueue(UnitKind.Bomber);
            }
            else if (producer == ProducerKind.Airport && slot == 0) GameRoot.I.Enqueue(UnitKind.Fighter);
        }

        bool CanShape(int x, int z)
        {
            if (!board.InBounds(x, z) || board.IsCommand(x, z)) return false;
            if (defenses.At(x, z) != null || !army.CellFree(x, z)) return false;
            if (mode == BuildMode.Lower && (board.IsWater(x, z) || board.CellHeight(x, z) <= 0)) return false;
            if (mode == BuildMode.Raise && !board.IsWater(x, z) && board.CellHeight(x, z) >= GameConfig.MaxHeight) return false;
            if (mode == BuildMode.Clear && board.CellHeight(x, z) == 1 && !board.IsWater(x, z) && board.surface[board.Index(x, z)] == GridBoard.SurfaceDirt) return false;
            if ((mode == BuildMode.Mine || mode == BuildMode.Slow) && !defenses.CanOccupy(x, z)) return false;
            return true;
        }

        void TryPlace(int x, int z)
        {
            if (mode == BuildMode.Raise || mode == BuildMode.Lower || mode == BuildMode.Clear || mode == BuildMode.Ditch)
            {
                bool changed = false;
                if (mode == BuildMode.Raise) changed = board.Raise(x, z);
                else if (mode == BuildMode.Lower) changed = board.Lower(x, z);
                else if (mode == BuildMode.Clear) changed = board.ClearCell(x, z);
                else changed = board.Ditch(x, z);
                if (!changed || GameRoot.I == null) return;
                if (GameRoot.I.terrain != null) GameRoot.I.terrain.Rebuild(board);
                GameRoot.I.RefreshFlow();
                if (GameRoot.I.fx != null) GameRoot.I.fx.Build();
                return;
            }
            if (mode == BuildMode.Mine || mode == BuildMode.Slow)
            {
                int cost = mode == BuildMode.Mine ? 18 : 22;
                if (GameRoot.I.supplies < cost) return;
                if (!defenses.PlaceTrap(x, z, mode == BuildMode.Mine ? 1 : 2)) return;
                GameRoot.I.supplies -= cost;
                if (GameRoot.I.fx != null) GameRoot.I.fx.Build();
                return;
            }
            if (mode == BuildMode.Hold)
            {
                army.SetHold(x, z);
                return;
            }
            if (mode == BuildMode.Upgrade)
            {
                Wall wall = defenses.At(x, z) as Wall;
                int upgradeCost = FactionCatalog.UpgradeCost(FactionCatalog.Active());
                if (wall == null || GameRoot.I.supplies < upgradeCost) return;
                if (!defenses.UpgradeWall(wall)) return;
                GameRoot.I.supplies -= upgradeCost;
                return;
            }
            if (mode == BuildMode.Turret)
            {
                float hp, range, damage, interval;
                int cost;
                FactionCatalog.TurretStats(FactionCatalog.Active(), out hp, out range, out damage, out interval, out cost);
                if (GameRoot.I.supplies < cost) return;
                if (!defenses.PlaceTurret(x, z)) return;
                GameRoot.I.supplies -= cost;
                return;
            }
            if (mode == BuildMode.Cannon)
            {
                float hp, range, damage, interval;
                int cost;
                FactionCatalog.CannonStats(FactionCatalog.Active(), out hp, out range, out damage, out interval, out cost);
                if (GameRoot.I.supplies < cost) return;
                if (!defenses.PlaceCannon(x, z)) return;
                GameRoot.I.supplies -= cost;
                return;
            }
            ProducerKind kind = ProducerKind.None;
            if (mode == BuildMode.Airport) kind = ProducerKind.Airport;
            else if (mode == BuildMode.Barracks) kind = ProducerKind.Barracks;
            else if (mode == BuildMode.Plant) kind = ProducerKind.Plant;
            if (kind == ProducerKind.None) return;
            int padCost = FactionCatalog.ProducerCost(FactionCatalog.Active(), kind);
            if (GameRoot.I.supplies < padCost) return;
            if (!defenses.PlaceProducer(kind, x, z)) return;
            GameRoot.I.supplies -= padCost;
        }

        public void ShowWallLine(int x0, int z0, int x1, int z1)
        {
            bool alongX = Mathf.Abs(x1 - x0) >= Mathf.Abs(z1 - z0);
            if (alongX) z1 = z0;
            else x1 = x0;
            EnsureLine();
            int shown = 0;
            int x = x0;
            int z = z0;
            int stepX = x0 == x1 ? 0 : (x1 > x0 ? 1 : -1);
            int stepZ = z0 == z1 ? 0 : (z1 > z0 ? 1 : -1);
            for (int n = 0; n < lineGhosts.Length; n++)
            {
                var ghostLine = lineGhosts[shown];
                ghostLine.SetActive(true);
                Vector3 pos = board.Center(x, z);
                pos.y = board.SurfaceY(x, z) + 0.45f;
                ghostLine.transform.position = pos;
                ghostLine.transform.rotation = alongX ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);
                bool open = defenses.CanOccupy(x, z);
                var rend = ghostLine.GetComponent<Renderer>();
                rend.material.color = open ? new Color(0.78f, 0.66f, 0.38f, 1f) : new Color(0.75f, 0.28f, 0.2f, 1f);
                shown++;
                if (x == x1 && z == z1) break;
                x += stepX;
                z += stepZ;
            }
            for (int i = shown; i < lineGhosts.Length; i++) lineGhosts[i].SetActive(false);
        }

        public void PlaceWallLine(int x0, int z0, int x1, int z1)
        {
            HideLine();
            bool alongX = Mathf.Abs(x1 - x0) >= Mathf.Abs(z1 - z0);
            if (alongX) z1 = z0;
            else x1 = x0;
            int stepX = x0 == x1 ? 0 : (x1 > x0 ? 1 : -1);
            int stepZ = z0 == z1 ? 0 : (z1 > z0 ? 1 : -1);
            int x = x0;
            int z = z0;
            for (int n = 0; n < 48; n++)
            {
                int wallCost = FactionCatalog.WallCost(FactionCatalog.Active());
                if (defenses.CanOccupy(x, z) && GameRoot.I.supplies >= wallCost && defenses.WallCount < 200)
                {
                    if (defenses.PlaceWall(x, z, false, alongX)) GameRoot.I.supplies -= wallCost;
                }
                if (x == x1 && z == z1) break;
                x += stepX;
                z += stepZ;
            }
        }

        void EnsureLine()
        {
            if (lineGhosts != null) return;
            lineGhosts = new GameObject[48];
            for (int i = 0; i < lineGhosts.Length; i++)
            {
                lineGhosts[i] = ProcMesh.Visual(ProcMesh.CubeMesh(), ProcMesh.MakeLit(new Color(0.78f, 0.66f, 0.38f), 0f, 0.12f), transform, Vector3.zero, 1f);
                lineGhosts[i].name = "WallGhost";
                lineGhosts[i].SetActive(false);
                lineGhosts[i].transform.localScale = new Vector3(1.02f, 0.72f, 0.7f);
            }
        }

        void HideLine()
        {
            if (lineGhosts == null) return;
            for (int i = 0; i < lineGhosts.Length; i++)
                if (lineGhosts[i] != null) lineGhosts[i].SetActive(false);
        }

        void ShowGhost(int x, int z, bool ok)
        {
            ghost.SetActive(true);
            Vector3 pos = board.Center(x, z);
            pos.y = board.SurfaceY(x, z) + 0.45f;
            bool pad = mode == BuildMode.Airport || mode == BuildMode.Barracks || mode == BuildMode.Plant;
            if (pad)
            {
                pos.x += 0.5f;
                pos.z += 0.5f;
                pos.y = board.SurfaceY(x, z) + 0.2f;
            }
            ghost.transform.position = pos;
            if (pad) ghost.transform.localScale = new Vector3(2f, 0.2f, 2f);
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

        public bool PickCell(out int x, out int z)
        {
            return CursorCell(out x, out z);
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

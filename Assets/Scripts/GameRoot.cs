using UnityEngine;

namespace Yonkers
{
    public class GameRoot : MonoBehaviour
    {
        public static GameRoot I;
        public RunPhase phase = RunPhase.Splash;
        public string notice = "";
        float splashLeft = 2.8f;
        public float supplies;
        public int kills;
        public int scrapEarned;
        public float damageMul = 1f;
        public int tech;
        public FogGrid fog = new FogGrid();
        public bool rewardGiven;
        public MetaProgress meta;
        public GridBoard board;
        public FlowField flow;
        public Defenses defenses;
        public Horde horde;
        public Army army;
        public BuildController build;
        public IsoCam cam;
        public CombatFx fx;
        public HudOverlay hud;
        public Structure selected;
        public MapPreset pendingPreset;
        public int pendingSeed;
        public CityVisuals city;
        public TerrainView terrain;
        RenderTexture miniTex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindObjectOfType<GameRoot>() != null) return;
            var go = new GameObject("Yonkers");
            go.AddComponent<GameRoot>();
        }

        void Awake()
        {
            if (I != null && I != this)
            {
                Destroy(gameObject);
                return;
            }
            I = this;
            meta = MetaProgress.Load();
            board = new GridBoard();
            board.Init();
            MapPreset backdrop = MapPreset.Farmland;
            int backdropSeed = 1;
            if (meta.mapSeed != 0)
            {
                backdrop = (MapPreset)Mathf.Clamp(meta.mapPreset, 0, 3);
                backdropSeed = meta.mapSeed;
            }
            MapGenerator.Generate(board, backdrop, backdropSeed);
            city = gameObject.AddComponent<CityVisuals>();
            city.Build(board, backdrop);
            terrain = gameObject.AddComponent<TerrainView>();
            terrain.Rebuild(board);

            flow = new FlowField();
            defenses = gameObject.AddComponent<Defenses>();
            defenses.Init(board);
            fx = gameObject.AddComponent<CombatFx>();
            fx.Init();
            horde = gameObject.AddComponent<Horde>();
            army = gameObject.AddComponent<Army>();
            CreateCameras();
            CityVisuals.ApplyAtmosphere(cam.Cam);
            horde.Init(board, flow, defenses, army);
            army.Init(board, horde, defenses);
            build = gameObject.AddComponent<BuildController>();
            build.Init(board, defenses, army);
            hud = gameObject.AddComponent<HudOverlay>();
            hud.mini = miniTex;
            phase = RunPhase.Splash;
            RefreshFlow();
            cam.Snap(BaseFocus());
            fog.Init();
            ApplyAudio();
            if (meta.HasProfile) defenses.ShowFaction(FactionCatalog.Color(meta.faction));
        }

        void Update()
        {
            if (phase == RunPhase.Splash)
            {
                splashLeft -= Time.deltaTime;
                if (splashLeft <= 0f || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape))
                    OpenMain();
            }
            if (phase == RunPhase.Combat && horde != null && horde.PaysIncome)
                supplies += GameConfig.WaitIncome * Time.deltaTime;
            if (phase == RunPhase.Menu && Input.GetKeyDown(KeyCode.Return)) StartRun();
            if ((phase == RunPhase.Victory || phase == RunPhase.Defeat) && Input.GetKeyDown(KeyCode.Return)) ReturnToMenu();
            if (phase == RunPhase.PlaceBase && Input.GetMouseButtonDown(0))
                TryPlaceBase();
        }

        void LateUpdate()
        {
            bool useFog = phase == RunPhase.Combat && meta != null && meta.fogOff == 0;
            Material mat = null;
            if (terrain != null)
            {
                var rend = terrain.GetComponentInChildren<MeshRenderer>();
                if (rend != null) mat = rend.sharedMaterial;
            }
            if (!useFog)
            {
                if (fog != null) fog.Push(mat, false);
                return;
            }
            fog.BeginFrame();
            if (defenses != null) defenses.Reveal(fog);
            if (army != null) army.Reveal(fog);
            fog.Push(mat, true);
            if (horde != null) horde.ApplyFog(fog);
            if (city != null) city.ApplyFog(fog);
        }

        void TryPlaceBase()
        {
            float s = Mathf.Max(1f, Screen.height / 720f);
            if (Input.mousePosition.y > Screen.height - 108f * s) return;
            int x, z;
            if (build == null || !build.PickCell(out x, out z)) return;
            if (!MapGenerator.CanHost(board, x, z))
            {
                notice = "NEED DRY GROUND";
                return;
            }
            notice = "";
            CommitBase(x, z);
        }

        public void OpenMain()
        {
            if (phase == RunPhase.Combat) return;
            notice = "";
            phase = RunPhase.MainMenu;
        }

        public void OpenSettings()
        {
            notice = "";
            phase = RunPhase.Settings;
        }

        public void BeginNewGame()
        {
            notice = "";
            phase = RunPhase.FactionSelect;
        }

        public void ChooseFaction(int index)
        {
            meta.ChooseFaction(index);
            defenses.ShowFaction(FactionCatalog.Color(index));
            notice = "";
            phase = RunPhase.MapSelect;
        }

        public void BeginPlacement(int preset)
        {
            pendingPreset = (MapPreset)Mathf.Clamp(preset, 0, 3);
            pendingSeed = Random.Range(1, 999983);
            notice = "";
            phase = RunPhase.PlaceBase;
            GameConfig.HasBase = false;
            PreviewMap();
        }

        public void RerollMap()
        {
            if (phase != RunPhase.PlaceBase) return;
            pendingSeed = Random.Range(1, 999983);
            notice = "";
            PreviewMap();
        }

        void PreviewMap()
        {
            board.Init();
            MapGenerator.Generate(board, pendingPreset, pendingSeed);
            if (city != null) city.Build(board, pendingPreset);
            if (terrain != null) terrain.Rebuild(board);
            if (defenses != null) defenses.ClearBuilt();
            if (cam != null)
            {
                cam.distance = 102f;
                cam.Snap(new Vector3(GameConfig.Width * 0.5f, 0f, GameConfig.Height * 0.5f));
            }
        }

        public void CommitBase(int x, int z)
        {
            GameConfig.PlaceAnchor(x, z);
            MapGenerator.FlattenPad(board, x, z);
            board.ClearBlocks();
            meta.mapPreset = (int)pendingPreset;
            meta.mapSeed = pendingSeed;
            meta.baseX = x;
            meta.baseZ = z;
            meta.baseSet = 1;
            meta.Save();
            if (city != null) city.Build(board, pendingPreset);
            if (terrain != null) terrain.Rebuild(board);
            if (defenses != null) defenses.Rebuild(board);
            if (army != null) army.Clear();
            if (horde != null) horde.Clear();
            RefreshFlow();
            if (meta.HasProfile && defenses != null) defenses.ShowFaction(FactionCatalog.Color(meta.faction));
            selected = null;
            if (cam != null)
            {
                cam.distance = 46f;
                cam.Snap(BaseFocus());
            }
            StartRun();
        }

        public void ConfirmMap(int preset)
        {
            BeginPlacement(preset);
        }

        public void UseMap(MapPreset preset, int seed)
        {
            if (seed == 0) seed = 1;
            meta.mapPreset = (int)preset;
            meta.mapSeed = seed;
            meta.Save();
            board.Init();
            MapGenerator.Generate(board, preset, seed);
            if (meta.baseSet == 1) GameConfig.PlaceAnchor(meta.baseX, meta.baseZ);
            else GameConfig.PlaceAnchor(GameConfig.WorldX, GameConfig.WorldZ);
            MapGenerator.FlattenPad(board, GameConfig.CpX, GameConfig.CpZ);
            if (city != null) city.Build(board, preset);
            if (terrain != null) terrain.Rebuild(board);
            if (defenses != null) defenses.Rebuild(board);
            if (army != null) army.Clear();
            if (horde != null) horde.Clear();
            RefreshFlow();
            if (meta.HasProfile && defenses != null) defenses.ShowFaction(FactionCatalog.Color(meta.faction));
            selected = null;
            if (cam != null) cam.Snap(BaseFocus());
        }

        public void Select(Structure structure)
        {
            selected = structure;
        }

        public bool Enqueue(UnitKind kind)
        {
            if (selected == null || meta == null || army == null || defenses == null) return false;
            if (!FactionCatalog.Accepts(meta.faction, selected.producer, kind)) return false;
            if (selected.queue.Count >= 4) return false;
            int cost = FactionCatalog.Cost(meta.faction, kind);
            if (supplies < cost) return false;
            if (army.Count(kind) + defenses.Pending(kind) >= FactionCatalog.Cap(meta.faction, kind)) return false;
            supplies -= cost;
            selected.queue.Add(kind);
            selected.autoKind = kind;
            return true;
        }

        public bool EnqueueOn(Structure pad, UnitKind kind)
        {
            if (pad == null || meta == null || army == null || defenses == null) return false;
            if (!FactionCatalog.Accepts(meta.faction, pad.producer, kind)) return false;
            if (pad.queue.Count >= 4) return false;
            int cost = FactionCatalog.Cost(meta.faction, kind);
            if (supplies < cost) return false;
            if (army.Count(kind) + defenses.Pending(kind) >= FactionCatalog.Cap(meta.faction, kind)) return false;
            supplies -= cost;
            pad.queue.Add(kind);
            pad.autoKind = kind;
            return true;
        }

        public bool Research(int bit, int cost)
        {
            if (phase != RunPhase.Combat || (tech & bit) != 0 || supplies < cost) return false;
            supplies -= cost;
            tech |= bit;
            if (fx != null) fx.Build();
            return true;
        }

        public void LoadGame()
        {
            if (!MetaProgress.FileExists() || !meta.HasProfile)
            {
                notice = "NO SAVE";
                phase = RunPhase.MainMenu;
                return;
            }
            notice = "";
            int seed = meta.mapSeed != 0 ? meta.mapSeed : 1;
            MapPreset preset = meta.mapSeed != 0 ? (MapPreset)Mathf.Clamp(meta.mapPreset, 0, 3) : MapPreset.Farmland;
            UseMap(preset, seed);
            phase = RunPhase.Menu;
        }

        public void ApplyAudio()
        {
            float level = meta != null ? meta.volume : 0.8f;
            if (fx != null && fx.muted) level = 0f;
            AudioListener.volume = level;
        }

        public void RefreshFlow()
        {
            if (defenses != null) defenses.ApplyOccupancy();
            if (flow != null && board != null)
                flow.Rebuild(board, GameConfig.CpX, GameConfig.CpZ, GameConfig.CpW, GameConfig.CpH);
        }

        public void StartRun()
        {
            if (phase == RunPhase.Combat || meta == null || !meta.HasProfile) return;
            defenses.ResetForRun();
            army.Clear();
            horde.Begin();
            kills = 0;
            scrapEarned = 0;
            rewardGiven = false;
            supplies = GameConfig.StartSupplies + meta.supplyRank * GameConfig.SupplyPerRank;
            damageMul = 1f + meta.gunneryRank * GameConfig.GunneryPerRank;
            tech = 0;
            if (fog != null) fog.Reset();
            phase = RunPhase.Combat;
            RefreshFlow();
            if (build != null) build.mode = BuildMode.Wall;
            selected = null;
            defenses.ShowFaction(FactionCatalog.Color(meta.faction));
            cam.Snap(BaseFocus());
        }

        public void EndRun(bool victory)
        {
            if (phase != RunPhase.Combat) return;
            phase = victory ? RunPhase.Victory : RunPhase.Defeat;
            if (rewardGiven) return;
            rewardGiven = true;
            int waves = horde != null ? horde.WavesStarted : 0;
            scrapEarned = kills / 8 + waves * 6 + (victory ? 24 : 0);
            meta.scrap += scrapEarned;
            if (waves > meta.bestWave) meta.bestWave = waves;
            meta.runs++;
            meta.Save();
        }

        public void ReturnToMenu()
        {
            defenses.ResetForRun();
            army.Clear();
            horde.Clear();
            phase = RunPhase.Menu;
            RefreshFlow();
        }

        public void RegisterKill()
        {
            if (phase != RunPhase.Combat) return;
            kills++;
            supplies += GameConfig.KillSupply;
        }

        public bool BuySupply()
        {
            int cost = GameConfig.PerkCost(meta.supplyRank);
            if (phase != RunPhase.Menu || cost < 0 || meta.scrap < cost) return false;
            meta.scrap -= cost;
            meta.supplyRank++;
            meta.Save();
            return true;
        }

        public bool BuyGunnery()
        {
            int cost = GameConfig.PerkCost(meta.gunneryRank);
            if (phase != RunPhase.Menu || cost < 0 || meta.scrap < cost) return false;
            meta.scrap -= cost;
            meta.gunneryRank++;
            meta.Save();
            return true;
        }

        public bool BuyRank(string branch)
        {
            if (phase != RunPhase.Menu || meta == null) return false;
            int rank = RankOf(branch);
            int cost = SkillTree.Cost(rank);
            if (cost < 0 || meta.scrap < cost) return false;
            meta.scrap -= cost;
            SetRank(branch, rank + 1);
            meta.Save();
            return true;
        }

        int RankOf(string branch)
        {
            if (branch == "eng") return meta.engRank;
            if (branch == "air") return meta.airRank;
            if (branch == "scout") return meta.scoutRank;
            if (branch == "log") return meta.logisticsRank;
            return 3;
        }

        void SetRank(string branch, int rank)
        {
            if (branch == "eng") meta.engRank = rank;
            else if (branch == "air") meta.airRank = rank;
            else if (branch == "scout") meta.scoutRank = rank;
            else if (branch == "log") meta.logisticsRank = rank;
        }

        Vector3 BaseFocus()
        {
            float y = board != null ? board.SurfaceY(GameConfig.CpX, GameConfig.CpZ) : 0f;
            return new Vector3(
                (GameConfig.CpX + GameConfig.CpW * 0.5f) * GameConfig.Cell,
                y,
                (GameConfig.CpZ + GameConfig.CpH * 0.5f) * GameConfig.Cell);
        }

        void CreateCameras()
        {
            Camera[] existing = FindObjectsOfType<Camera>();
            for (int i = 0; i < existing.Length; i++)
            {
                existing[i].tag = "Untagged";
                existing[i].gameObject.SetActive(false);
            }

            var camGo = new GameObject("IsoCamera");
            camGo.tag = "MainCamera";
            var camera = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            cam = camGo.AddComponent<IsoCam>();
            camera.fieldOfView = 32f;

            miniTex = new RenderTexture(256, 256, 16);
            miniTex.filterMode = FilterMode.Point;
            var miniGo = new GameObject("DroneCamera");
            var mini = miniGo.AddComponent<Camera>();
            mini.orthographic = true;
            mini.orthographicSize = GameConfig.Height * 0.52f;
            mini.transform.position = new Vector3(GameConfig.Width * 0.5f, 50f, GameConfig.Height * 0.5f);
            mini.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            mini.clearFlags = CameraClearFlags.SolidColor;
            mini.backgroundColor = new Color(0.20f, 0.12f, 0.10f);
            mini.targetTexture = miniTex;
            mini.depth = camera.depth - 1;
            miniGo.AddComponent<DroneFog>();
        }
    }

    public class DroneFog : MonoBehaviour
    {
        bool previous;

        void OnPreRender()
        {
            previous = RenderSettings.fog;
            RenderSettings.fog = false;
        }

        void OnPostRender()
        {
            RenderSettings.fog = previous;
        }
    }
}

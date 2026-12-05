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
            var city = gameObject.AddComponent<CityVisuals>();
            city.Build(board);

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
            if (phase == RunPhase.Combat && horde != null && horde.IsWaiting)
                supplies += GameConfig.WaitIncome * Time.deltaTime;
            if (phase == RunPhase.Menu && Input.GetKeyDown(KeyCode.Return)) StartRun();
            if ((phase == RunPhase.Victory || phase == RunPhase.Defeat) && Input.GetKeyDown(KeyCode.Return)) ReturnToMenu();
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
            StartRun();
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
            defenses.ShowFaction(FactionCatalog.Color(meta.faction));
            defenses.ResetForRun();
            army.Clear();
            horde.Clear();
            phase = RunPhase.Menu;
            RefreshFlow();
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
            phase = RunPhase.Combat;
            RefreshFlow();
            if (build != null) build.mode = BuildMode.Wall;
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

        static Vector3 BaseFocus()
        {
            return new Vector3(
                (GameConfig.CpX + GameConfig.CpW * 0.5f) * GameConfig.Cell,
                0f,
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

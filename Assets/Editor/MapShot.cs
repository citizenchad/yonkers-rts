using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Yonkers.EditorTools
{
    [InitializeOnLoad]
    public static class MapShot
    {
        const string Flag = "Yonkers.MapShot";
        static int stage;
        static int frame;
        static int savedFaction = -1;
        static bool sawZombies;
        static double started;
        static readonly StringBuilder log = new StringBuilder();
        static readonly System.Collections.Generic.List<string> errors = new System.Collections.Generic.List<string>();

        static MapShot()
        {
            if (!SessionState.GetBool(Flag, false)) return;
            started = EditorApplication.timeSinceStartup;
            Application.logMessageReceived += OnLog;
            EditorApplication.update += Tick;
        }

        public static void Play()
        {
            string savePath = SavePath();
            string backup = savePath + ".qa-backup";
            if (File.Exists(savePath)) File.Copy(savePath, backup, true);
            SessionState.SetBool(Flag, true);
            EditorApplication.isPlaying = true;
        }

        static void OnLog(string condition, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            if (errors.Count < 24) errors.Add(type + ": " + condition);
        }

        static void Tick()
        {
            frame++;
            if (EditorApplication.timeSinceStartup - started > 150d)
            {
                Finish("timeout");
                return;
            }
            if (!EditorApplication.isPlaying) return;
            GameRoot root = GameRoot.I;
            if (root == null) return;
            if (savedFaction < 0) savedFaction = root.meta.faction;

            if (stage == 0)
            {
                root.meta.faction = 0;
                root.BeginPlacement(0);
                stage = 1;
                frame = 0;
                return;
            }
            if (stage >= 1 && stage <= 4 && frame >= 8)
            {
                string[] names = { "farmland", "hills", "swamp", "bottleneck" };
                log.AppendLine(names[stage - 1] + " " + MeshLine());
                Shot(names[stage - 1]);
                if (stage < 4)
                {
                    root.BeginPlacement(stage);
                    frame = 0;
                }
                stage++;
                Flush();
                return;
            }
            if (stage == 5)
            {
                root.RerollMap();
                log.AppendLine("reroll seed " + root.pendingSeed + " " + MeshLine());
                Shot("placement");
                log.AppendLine("schedule " + GameConfig.WaveCount(0) + "," + GameConfig.WaveCount(1) + "," + GameConfig.WaveCount(4) + "," + GameConfig.WaveCount(8) + "," + GameConfig.WaveCount(20));
                log.AppendLine("delay " + GameConfig.WaveDelay(0) + "," + GameConfig.WaveDelay(1) + "," + GameConfig.WaveDelay(8));
                ShowFaction(root, 2, "faction-air", ProducerKind.Airport, UnitKind.Scout);
                ShowFaction(root, 1, "faction-balanced", ProducerKind.Barracks, UnitKind.Rifle);
                ShowFaction(root, 0, "faction-ground", ProducerKind.Plant, UnitKind.Tank);
                bool raised = root.board.Raise(GameConfig.BuildMinX + 2, GameConfig.BuildMinZ + 3);
                if (root.terrain != null) root.terrain.Rebuild(root.board);
                root.RefreshFlow();
                log.AppendLine("terraform " + raised + " height " + root.board.CellHeight(GameConfig.BuildMinX + 2, GameConfig.BuildMinZ + 3) + " terrain " + (GameObject.Find("Terrain") != null));
                int wx = GameConfig.YardMinX + 2;
                int wz = GameConfig.YardMinZ + 2;
                root.build.mode = BuildMode.Wall;
                root.build.ShowWallLine(wx, wz, wx, wz + 6);
                if (root.cam != null)
                {
                    root.cam.distance = 28f;
                    root.cam.Snap(new Vector3(wx + 0.5f, 0f, wz + 3f));
                }
                Shot("wall-drag");
                root.build.PlaceWallLine(wx, wz, wx, wz + 6);
                Shot("wall-line");
                bool wall = root.defenses.At(wx, wz + 1) is Wall;
                bool gun = root.defenses.PlaceTurret(wx + 2, wz + 2);
                bool waiting = root.horde != null && root.horde.IsWaiting && root.horde.wave == 0;
                log.AppendLine("placed phase " + root.phase + " firstWaveHeld " + waiting + " wall " + wall + " turret " + gun + " " + MeshLine());
                Shot("placed");
                if (root.horde != null) root.horde.CallNext();
                log.AppendLine("afterStart waiting " + root.horde.IsWaiting + " wave " + root.horde.wave + " allSpawned " + root.horde.allSpawned);
                stage = 6;
                frame = 0;
                Flush();
                return;
            }
            if (stage == 6)
            {
                Time.timeScale = 12f;
                if (root.horde != null && root.horde.Alive > 0) sawZombies = true;
                bool nextWave = root.horde != null && root.horde.wave >= 1 && root.horde.IsWaiting && !root.horde.allSpawned;
                bool postAlive = root.defenses != null && root.defenses.command != null && root.defenses.CpFraction > 0f;
                if ((sawZombies && nextWave) || (sawZombies && frame > 900) || frame > 3200)
                {
                    log.AppendLine("combat zombiesSeen " + sawZombies + " alive " + (root.horde != null ? root.horde.Alive : -1) + " wave " + (root.horde != null ? root.horde.wave : -1) + " waiting " + (root.horde != null && root.horde.IsWaiting) + " allSpawned " + (root.horde != null && root.horde.allSpawned) + " post " + (root.defenses != null ? root.defenses.CpFraction : 0f) + " phase " + root.phase + " postAlive " + postAlive + " nextWave " + nextWave);
                    if (root.cam != null)
                    {
                        root.cam.distance = 40f;
                        root.cam.Snap(root.cam.focus);
                    }
                    Shot("combat");
                    Finish("done");
                }
            }
        }

        static string MeshLine()
        {
            var terrain = GameObject.Find("Terrain");
            if (terrain == null) return "NO TERRAIN";
            var filter = terrain.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) return "NO MESH";
            Vector3[] verts = filter.sharedMesh.vertices;
            float minY = 99f;
            float maxY = -99f;
            for (int i = 0; i < verts.Length; i++)
            {
                if (verts[i].y < minY) minY = verts[i].y;
                if (verts[i].y > maxY) maxY = verts[i].y;
            }
            return "verts " + verts.Length + " y " + minY.ToString("0.00") + ".." + maxY.ToString("0.00");
        }

        static void ShowFaction(GameRoot root, int faction, string shot, ProducerKind pad, UnitKind unit)
        {
            root.phase = RunPhase.Menu;
            root.meta.data.profile = 1;
            root.meta.faction = faction;
            root.BeginPlacement(0);
            int x = GameConfig.Width / 2;
            int z = GameConfig.Height / 2;
            if (!MapGenerator.CanHost(root.board, x, z)) { x = GameConfig.CpX; z = GameConfig.CpZ; }
            root.CommitBase(x, z);
            int px = GameConfig.BuildMinX + 2;
            int pz = GameConfig.BuildMinZ + 2;
            bool built = root.defenses.PlaceProducer(pad, px, pz);
            bool unitOk = root.army.Deploy(unit, px + 3, pz + 2);
            if (root.cam != null)
            {
                root.cam.distance = 36f;
                root.cam.Snap(new Vector3(GameConfig.CpX + 1f, 0f, GameConfig.CpZ + 1f));
            }
            log.AppendLine(shot + " built " + built + " unit " + unitOk + " phase " + root.phase);
            Shot(shot);
            if (unit == UnitKind.Scout && unitOk) CaptureFlight(root);
        }

        static void CaptureFlight(GameRoot root)
        {
            Soldier plane = root.army.First(UnitKind.Scout);
            if (plane == null)
            {
                log.AppendLine("flight missing");
                return;
            }
            float y0 = plane.transform.position.y;
            for (int i = 0; i < 12; i++) plane.Tick(0.12f);
            log.AppendLine("takeoff y " + y0.ToString("0.00") + " -> " + plane.transform.position.y.ToString("0.00") + " flight " + plane.flight + " fuel " + plane.fuel.ToString("0.0"));
            FramePlane(root, plane.transform);
            Shot("plane-takeoff");
            for (int i = 0; i < 18; i++) plane.Tick(0.12f);
            log.AppendLine("flying flight " + plane.flight + " y " + plane.transform.position.y.ToString("0.00") + " fuel " + plane.fuel.ToString("0.0"));
            FramePlane(root, plane.transform);
            Shot("plane-fly");
            plane.fuel = 0.3f;
            for (int i = 0; i < 8; i++) plane.Tick(0.12f);
            log.AppendLine("rtb flight " + plane.flight + " fuel " + plane.fuel.ToString("0.0") + " dist " + Vector3.Distance(plane.transform.position, plane.hold).ToString("0.0"));
            FramePlane(root, plane.transform);
            Shot("plane-rtb");
            for (int i = 0; i < 40; i++) plane.Tick(0.15f);
            log.AppendLine("after rtb flight " + plane.flight + " fuel " + plane.fuel.ToString("0.0") + " y " + plane.transform.position.y.ToString("0.00"));
        }

        static void FramePlane(GameRoot root, Transform plane)
        {
            if (root.cam == null || plane == null) return;
            Camera cam = root.cam.Cam;
            Vector3 pos = plane.position;
            cam.transform.position = pos + new Vector3(-6.5f, 4.5f, -6.5f);
            cam.transform.LookAt(pos);
        }

        static string OutDir()
        {
            return Path.Combine(Directory.GetCurrentDirectory(), "qa-screenshots");
        }

        static void Shot(string name)
        {
            Camera cam = Camera.main;
            if (cam == null) { log.AppendLine(name + " no camera"); return; }
            string dir = OutDir();
            Directory.CreateDirectory(dir);
            var rt = new RenderTexture(1280, 720, 24);
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0f, 0f, 1280f, 720f), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = prev;
            RenderTexture.active = null;
            Object.Destroy(rt);
            Object.Destroy(tex);
        }

        static void Flush()
        {
            string dir = OutDir();
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "qa.txt"), log.ToString());
        }

        static string SavePath()
        {
            return Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile), "AppData", "LocalLow", "DefaultCompany", "Grok Sandbox", "yonkers_meta.json");
        }

        static void Finish(string why)
        {
            SessionState.SetBool(Flag, false);
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            log.AppendLine(why);
            log.AppendLine("errors " + errors.Count);
            for (int i = 0; i < errors.Count; i++) log.AppendLine(errors[i]);
            Flush();
            string savePath = SavePath();
            string backup = savePath + ".qa-backup";
            if (File.Exists(backup))
            {
                File.Copy(backup, savePath, true);
                File.Delete(backup);
            }
            EditorApplication.isPlaying = false;
            EditorApplication.Exit(0);
        }
    }
}

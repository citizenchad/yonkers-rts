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
        static bool airShot;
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
                bool ordered = false;
                float moved = 0f;
                bool rifle = root.army.Deploy(UnitKind.Rifle, wx + 4, wz + 1);
                Soldier mover = root.army.First(UnitKind.Rifle);
                if (rifle && mover != null)
                {
                    float x0 = mover.transform.position.x;
                    root.army.Select(mover, false);
                    root.army.OrderSelected(wx + 7, wz + 1);
                    root.army.FlushPaths();
                    ordered = mover.pathCount > 1;
                    for (int i = 0; i < 24; i++) mover.Tick(0.12f);
                    moved = mover.transform.position.x - x0;
                }
                int seen = 0;
                if (root.fog != null)
                {
                    root.fog.Reset();
                    root.fog.BeginFrame();
                    root.defenses.Reveal(root.fog);
                    if (root.army != null) root.army.Reveal(root.fog);
                    seen = root.fog.VisibleCount();
                }
                log.AppendLine("placed phase " + root.phase + " firstWaveHeld " + waiting + " wall " + wall + " turret " + gun + " anchor " + GameConfig.CpX + "," + GameConfig.CpZ + " supplies " + Mathf.FloorToInt(root.supplies) + " path " + ordered + " moved " + moved.ToString("0.0") + " fog " + seen + " " + MeshLine());
                Shot("placed");
                CaptureFire(root);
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
                if (!airShot && root.horde != null && root.horde.Alive >= 4)
                {
                    airShot = true;
                    CaptureStrafe(root);
                }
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

        static void CaptureFire(GameRoot root)
        {
            if (root.city == null || root.board == null)
            {
                log.AppendLine("fire missing");
                return;
            }
            var terrain = GameObject.Find("Terrain");
            if (terrain != null)
            {
                var rend = terrain.GetComponent<Renderer>();
                if (rend != null && rend.sharedMaterial != null && rend.sharedMaterial.HasProperty("_FogOn"))
                    rend.sharedMaterial.SetFloat("_FogOn", 0f);
            }
            Burnable tree = root.city.NearestTree(new Vector3(8f, 0f, 40f));
            if (tree == null)
            {
                log.AppendLine("fire no-tree trees " + root.city.TreeCount());
                return;
            }
            int cx = tree.cellX;
            int cz = tree.cellZ;
            Vector3 spark = tree.transform.position;
            int trees = root.city.TreeCount();
            CityVisuals.TryScorch(spark, UnitKind.Rifle);
            int rifle = root.city.BurningCount();
            CityVisuals.TryScorch(spark, UnitKind.Gunship);
            int started = root.city.BurningCount();
            ShowNear(root.city, spark, 16f);
            FrameFire(spark);
            Shot("fire-start");
            for (int i = 0; i < 14; i++) root.city.TickFires(0.1f);
            int mid = root.city.BurningCount();
            int spreadMid = root.city.spreadCount;
            ShowNear(root.city, spark, 16f);
            FrameFire(spark);
            Shot("fire-spread");
            int peak = started;
            int guard = 0;
            while (root.city.BurningCount() > 0 && guard < 120)
            {
                root.city.TickFires(0.2f);
                int now = root.city.BurningCount();
                if (now > peak) peak = now;
                guard++;
            }
            bool open = root.board.InBounds(cx, cz) && !root.board.staticBlocked[root.board.Index(cx, cz)];
            bool farSafe = true;
            Burnable far = root.city.NearestTree(spark + new Vector3(22f, 0f, 0f));
            if (far != null)
            {
                float dx = far.transform.position.x - spark.x;
                float dz = far.transform.position.z - spark.z;
                if (dx * dx + dz * dz > 14f * 14f && (far.burning || far.dead)) farSafe = false;
            }
            ShowNear(root.city, spark, 16f);
            FrameFire(spark);
            Shot("fire-cleared");
            log.AppendLine("fire trees " + trees + " rifle " + rifle + " gunship " + started + " mid " + mid + " spread " + spreadMid + " dead " + root.city.deadTrees + " still " + root.city.BurningCount() + " open " + open + " farSafe " + farSafe + " peak " + peak);
        }

        static void ShowNear(CityVisuals city, Vector3 spark, float radius)
        {
            if (city == null) return;
            float r2 = radius * radius;
            var burns = city.GetComponentsInChildren<Burnable>(true);
            for (int i = 0; i < burns.Length; i++)
            {
                if (burns[i] == null || burns[i].dead) continue;
                float dx = burns[i].transform.position.x - spark.x;
                float dz = burns[i].transform.position.z - spark.z;
                if (dx * dx + dz * dz > r2) continue;
                var rends = burns[i].GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < rends.Length; r++)
                    if (rends[r] != null) rends[r].enabled = true;
            }
        }

        static void FrameFire(Vector3 spark)
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 look = spark + Vector3.up * 1.3f;
            cam.transform.position = look + new Vector3(-5.2f, 3.4f, -4.4f);
            cam.transform.LookAt(look);
        }

        static void CaptureStrafe(GameRoot root)
        {
            Vector3 pad = new Vector3(GameConfig.CpX + 1f, 0f, GameConfig.CpZ + 1f);
            ZombieAgent zombie = root.horde.FindNearest(pad, 36f);
            if (zombie == null)
            {
                airShot = false;
                return;
            }
            int cellX = GameConfig.CpX + 1;
            int cellZ = GameConfig.CpZ + 4;
            bool spawned = root.army.Deploy(UnitKind.Gunship, cellX, cellZ);
            Soldier gun = root.army.First(UnitKind.Gunship);
            if (!spawned || gun == null)
            {
                log.AppendLine("strafe spawn " + spawned);
                return;
            }
            Vector3 zp = zombie.transform.position;
            float before = zombie.hp;
            gun.flight = 2;
            gun.fuel = gun.fuelMax * 0.72f;
            gun.hold = pad;
            gun.nose = -14f;
            gun.roll = 18f;
            gun.transform.position = zp + new Vector3(-8f, 4.4f, -2.5f);
            gun.transform.rotation = Quaternion.Euler(gun.nose, 20f, gun.roll);
            for (int i = 0; i < 14; i++) gun.Tick(0.08f);
            float after = zombie != null ? zombie.hp : 0f;
            log.AppendLine("strafe flight " + gun.flight + " fuel " + gun.fuel.ToString("0.0") + " nose " + gun.nose.ToString("0.0") + " roll " + gun.roll.ToString("0.0") + " hp " + before.ToString("0.0") + " -> " + after.ToString("0.0") + " dmg " + gun.damage.ToString("0") + " range " + gun.range.ToString("0.0"));
            FrameOffset(gun.transform, new Vector3(-7.5f, 2.4f, -6.5f));
            Shot("gunship-attack");
            if (root.army.First(UnitKind.Scout) == null)
                root.army.Deploy(UnitKind.Scout, GameConfig.CpX + 2, GameConfig.CpZ + 3);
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

        static void CaptureRoster(GameRoot root, int faction)
        {
            if (root.army == null || root.board == null) return;
            UnitKind[] kinds;
            string name;
            if (faction == 2)
            {
                kinds = new[] { UnitKind.Scout, UnitKind.Gunship, UnitKind.Bomber };
                name = "look-lanterns";
            }
            else if (faction == 1)
            {
                kinds = new[] { UnitKind.Rifle, UnitKind.Engineer, UnitKind.Fighter };
                name = "look-marshals";
            }
            else
            {
                kinds = new[] { UnitKind.Rifle, UnitKind.Mortar, UnitKind.Tank, UnitKind.Artillery };
                name = "look-wardens";
            }
            int wx = GameConfig.CpX + 2;
            int wz = GameConfig.CpZ + 3;
            root.defenses.PlaceWall(wx, wz, false, true);
            root.defenses.PlaceWall(wx + 1, wz, false, true);
            root.defenses.PlaceTurret(GameConfig.CpX - 2, GameConfig.CpZ + 1);
            int lined = 0;
            for (int i = 0; i < kinds.Length; i++)
            {
                Soldier s = root.army.First(kinds[i]);
                if (s == null)
                {
                    int sx = GameConfig.CpX - 1 + i;
                    int sz = GameConfig.CpZ - 3;
                    if (!root.army.Deploy(kinds[i], sx, sz)) continue;
                    s = root.army.First(kinds[i]);
                }
                if (s == null) continue;
                Vector3 p = root.board.Center(GameConfig.CpX - 1 + i, GameConfig.CpZ - 3);
                p.y = root.board.SurfaceY(GameConfig.CpX, GameConfig.CpZ) + (s.flying ? 0.55f : 0f);
                s.transform.position = p;
                s.transform.rotation = Quaternion.LookRotation(Vector3.forward);
                if (s.flying)
                {
                    s.flight = 4;
                    s.nose = 0f;
                    s.roll = 0f;
                }
                lined++;
            }
            var terrain = GameObject.Find("Terrain");
            if (terrain != null)
            {
                var rend = terrain.GetComponent<Renderer>();
                if (rend != null && rend.sharedMaterial != null && rend.sharedMaterial.HasProperty("_FogOn"))
                    rend.sharedMaterial.SetFloat("_FogOn", 0f);
            }
            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector3 look = root.board.Center(GameConfig.CpX, GameConfig.CpZ) + new Vector3(0.5f, 0.9f, -0.4f);
                cam.transform.position = look + new Vector3(-8.5f, 6.2f, -7.2f);
                cam.transform.LookAt(look);
            }
            log.AppendLine(name + " lined " + lined);
            Shot(name);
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
            CaptureRoster(root, faction);
            if (unit == UnitKind.Scout && unitOk)
            {
                CaptureFlight(root);
                CaptureAir(root);
            }
        }

        static void Pose(Soldier plane, Vector3 pos, Quaternion rot)
        {
            if (plane == null) return;
            plane.flight = 4;
            plane.fuel = plane.fuelMax;
            plane.nose = rot.eulerAngles.x > 180f ? rot.eulerAngles.x - 360f : rot.eulerAngles.x;
            plane.roll = rot.eulerAngles.z > 180f ? rot.eulerAngles.z - 360f : rot.eulerAngles.z;
            plane.transform.position = pos;
            plane.transform.rotation = rot;
        }

        static void FrameOffset(Transform plane, Vector3 offset)
        {
            Camera cam = Camera.main;
            if (cam == null || plane == null) return;
            cam.transform.position = plane.position + offset;
            cam.transform.LookAt(plane.position);
        }

        static void CaptureAir(GameRoot root)
        {
            int px = GameConfig.BuildMinX + 4;
            int pz = GameConfig.BuildMinZ + 6;
            bool gunOk = root.army.Deploy(UnitKind.Gunship, px, pz);
            bool fightOk = root.army.Deploy(UnitKind.Fighter, px + 2, pz);
            Soldier gun = root.army.First(UnitKind.Gunship);
            Soldier scout = root.army.First(UnitKind.Scout);
            Soldier fighter = root.army.First(UnitKind.Fighter);
            log.AppendLine("air spawn gunship " + gunOk + " fighter " + fightOk);
            Vector3 park = new Vector3(14f, 8f, 18f);
            Pose(gun, park, Quaternion.identity);
            FrameOffset(gun.transform, new Vector3(9.2f, 1.35f, 0.15f));
            Shot("gunship-side");
            FrameOffset(gun.transform, new Vector3(0f, 1.05f, 8.4f));
            Shot("gunship-front");
            FrameOffset(gun.transform, new Vector3(0.35f, 11f, -0.9f));
            Shot("gunship-top");
            if (scout != null) Pose(scout, park + new Vector3(-7f, 0.2f, 1.5f), Quaternion.Euler(4f, 18f, -24f));
            if (fighter != null) Pose(fighter, park + new Vector3(7.2f, -0.15f, 1.2f), Quaternion.Euler(-6f, -16f, 32f));
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = park + new Vector3(-1.5f, 3.6f, -16f);
                cam.transform.LookAt(park + new Vector3(0.4f, 0.2f, 0.5f));
            }
            Shot("air-lineup");
            if (gun == null) return;
            gun.flight = 1;
            gun.fuel = gun.fuelMax;
            gun.nose = 10f;
            gun.roll = 0f;
            gun.transform.position = gun.hold + Vector3.up * 0.25f;
            gun.transform.rotation = Quaternion.LookRotation(Vector3.forward);
            for (int i = 0; i < 18; i++) gun.Tick(0.12f);
            log.AppendLine("gunship-fly flight " + gun.flight + " y " + gun.transform.position.y.ToString("0.00") + " fuel " + gun.fuel.ToString("0.0") + " nose " + gun.nose.ToString("0.0") + " roll " + gun.roll.ToString("0.0"));
            FramePlane(root, gun.transform, 12f);
            Shot("gunship-fly");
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
            FramePlane(root, plane.transform, 10f);
            Shot("plane-takeoff");
            for (int i = 0; i < 18; i++) plane.Tick(0.12f);
            log.AppendLine("flying flight " + plane.flight + " y " + plane.transform.position.y.ToString("0.00") + " fuel " + plane.fuel.ToString("0.0") + " nose " + plane.nose.ToString("0.0") + " roll " + plane.roll.ToString("0.0"));
            FramePlane(root, plane.transform, 10f);
            Shot("plane-fly");
            plane.fuel = 0.3f;
            for (int i = 0; i < 8; i++) plane.Tick(0.12f);
            log.AppendLine("rtb flight " + plane.flight + " fuel " + plane.fuel.ToString("0.0") + " dist " + Vector3.Distance(plane.transform.position, plane.hold).ToString("0.0") + " nose " + plane.nose.ToString("0.0") + " roll " + plane.roll.ToString("0.0"));
            FramePlane(root, plane.transform, 10f);
            Shot("plane-rtb");
            for (int i = 0; i < 40; i++) plane.Tick(0.15f);
            log.AppendLine("after rtb flight " + plane.flight + " fuel " + plane.fuel.ToString("0.0") + " y " + plane.transform.position.y.ToString("0.00"));
        }

        static void FramePlane(GameRoot root, Transform plane, float dist)
        {
            if (root.cam == null || plane == null) return;
            Camera cam = root.cam.Cam;
            Vector3 pos = plane.position;
            Vector3 offset = new Vector3(-1f, 0.55f, -1f).normalized * dist;
            cam.transform.position = pos + offset;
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

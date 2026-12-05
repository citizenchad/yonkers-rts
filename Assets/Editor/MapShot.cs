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
                root.meta.faction = 2;
                bool airPort = root.defenses.CanPlaceProducer(ProducerKind.Airport, 12, 16);
                bool airBarracks = root.defenses.CanPlaceProducer(ProducerKind.Barracks, 12, 16);
                root.meta.faction = 1;
                bool midBarracks = root.defenses.CanPlaceProducer(ProducerKind.Barracks, 12, 16);
                bool midAir = root.defenses.CanPlaceProducer(ProducerKind.Airport, 12, 16);
                bool midPlant = root.defenses.CanPlaceProducer(ProducerKind.Plant, 12, 16);
                root.meta.faction = 0;
                bool groundPlant = root.defenses.CanPlaceProducer(ProducerKind.Plant, 12, 16);
                bool groundAir = root.defenses.CanPlaceProducer(ProducerKind.Airport, 12, 16);
                log.AppendLine("air airport " + airPort + " barracks " + airBarracks);
                log.AppendLine("balanced barracks " + midBarracks + " airfield " + midAir + " plant " + midPlant);
                log.AppendLine("ground plant " + groundPlant + " airport " + groundAir);
                root.RerollMap();
                log.AppendLine("reroll seed " + root.pendingSeed + " " + MeshLine());
                int x = 12;
                int z = 18;
                if (!MapGenerator.CanHost(root.board, x, z)) { x = 18; z = 22; }
                root.CommitBase(x, z);
                bool terrain = GameObject.Find("Terrain") != null;
                bool waiting = root.horde != null && root.horde.IsWaiting && root.horde.wave == 0;
                bool wall = root.defenses.PlaceWall(13, 19, false);
                log.AppendLine("placed phase " + root.phase + " terrain " + terrain + " firstWaveHeld " + waiting + " wall " + wall + " " + MeshLine());
                Shot("placed");
                if (root.horde != null) root.horde.CallNext();
                log.AppendLine("afterStart waiting " + root.horde.IsWaiting + " wave " + root.horde.wave);
                stage = 6;
                frame = 0;
                Flush();
                return;
            }
            if (stage == 6)
            {
                if (root.horde != null && root.horde.Alive > 0) sawZombies = true;
                bool postAlive = root.defenses != null && root.defenses.command != null && root.defenses.CpFraction > 0f;
                if ((sawZombies && frame > 400) || frame > 2500)
                {
                    log.AppendLine("combat zombiesSeen " + sawZombies + " alive " + (root.horde != null ? root.horde.Alive : -1) + " wave " + (root.horde != null ? root.horde.wave : -1) + " post " + (root.defenses != null ? root.defenses.CpFraction : 0f) + " phase " + root.phase + " postAlive " + postAlive);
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

        static void Shot(string name)
        {
            Camera cam = Camera.main;
            if (cam == null) { log.AppendLine(name + " no camera"); return; }
            string dir = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "qa");
            Directory.CreateDirectory(dir);
            var rt = new RenderTexture(960, 540, 24);
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0f, 0f, 960f, 540f), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = prev;
            RenderTexture.active = null;
            Object.Destroy(rt);
            Object.Destroy(tex);
        }

        static void Flush()
        {
            string dir = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "qa");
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

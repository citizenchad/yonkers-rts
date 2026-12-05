using UnityEngine;

namespace Yonkers
{
    public class HudOverlay : MonoBehaviour
    {
        public RenderTexture mini;
        public string banner = "";
        public float bannerUntil;
        GUIStyle text;
        GUIStyle small;
        GUIStyle big;
        Texture2D pixel;
        float scale = 1f;

        public void Banner(string value)
        {
            banner = value;
            bannerUntil = Time.time + 2.2f;
        }

        public static bool BlocksWorld(Vector2 guiMouse)
        {
            if (GameRoot.I == null || GameRoot.I.phase != RunPhase.Combat) return false;
            float s = Mathf.Max(1f, Screen.height / 720f);
            if (guiMouse.y < 132f * s) return true;
            if (guiMouse.y > Screen.height - 132f * s) return true;
            Rect drone = new Rect(Screen.width - 208f * s, Screen.height - 132f * s - 188f * s, 196f * s, 176f * s);
            if (drone.Contains(guiMouse)) return true;
            return QueueRect(s).Contains(guiMouse);
        }

        void OnGUI()
        {
            if (GameRoot.I == null) return;
            Ensure();
            scale = Mathf.Max(1f, Screen.height / 720f);
            text.fontSize = Mathf.RoundToInt(16f * scale);
            small.fontSize = Mathf.RoundToInt(13f * scale);
            big.fontSize = Mathf.RoundToInt(42f * scale);
            RunPhase phase = GameRoot.I.phase;
            if (phase == RunPhase.Splash) DrawSplash();
            else if (phase == RunPhase.MainMenu) DrawMain();
            else if (phase == RunPhase.Settings) DrawSettings();
            else if (phase == RunPhase.FactionSelect) DrawFactions();
            else if (phase == RunPhase.MapSelect) DrawMaps();
            else if (phase == RunPhase.PlaceBase) DrawPlace();
            else if (phase == RunPhase.Menu) DrawMenu();
            else if (phase == RunPhase.Victory || phase == RunPhase.Defeat) DrawEnd();
            else DrawCombat();
        }

        void DrawCombat()
        {
            GameRoot root = GameRoot.I;
            Horde horde = root.horde;
            Rect top = R(12, 10, 360, 78);
            Panel(top);
            Label(new Rect(top.x + 12f * scale, top.y + 6f * scale, top.width - 120f * scale, 22f * scale), "YONKERS  WAVE " + horde.DisplayWave, text);
            if (root.meta != null && root.meta.HasProfile)
            {
                Color prev = small.normal.textColor;
                small.normal.textColor = FactionCatalog.Color(root.meta.faction);
                Label(new Rect(top.x + top.width - 130f * scale, top.y + 8f * scale, 118f * scale, 20f * scale), FactionCatalog.Name(root.meta.faction), small);
                small.normal.textColor = prev;
                Fill(new Rect(top.x, top.y + top.height - 3f * scale, top.width, 3f * scale), FactionCatalog.Color(root.meta.faction));
            }
            if (horde.IsWaiting)
            {
                string waveLabel = horde.wave == 0 ? "START WAVE" : "NEXT WAVE  " + Clock(horde.TimeUntilNext);
                Button(new Rect(top.x + 12f * scale, top.y + 32f * scale, top.width - 24f * scale, 36f * scale),
                    waveLabel, true, delegate { horde.CallNext(); });
            }
            else
            {
                string next = horde.spawning ? "INBOUND  " + horde.Inbound : "HOLD THE YARD";
                Label(new Rect(top.x + 12f * scale, top.y + 36f * scale, top.width, 22f * scale), next, small);
            }

            Rect contacts = new Rect(Screen.width - 250f * scale, 10f * scale, 236f * scale, 64f * scale);
            Panel(contacts);
            Label(new Rect(contacts.x + 12f * scale, contacts.y + 4f * scale, contacts.width, 18f * scale), "CONTACTS", small);
            Label(new Rect(contacts.x + 12f * scale, contacts.y + 22f * scale, contacts.width, 34f * scale), horde.Alive.ToString("000"), big);

            Rect obj = R(12, 96, 340, 28);
            Panel(obj);
            float frac = root.defenses != null ? root.defenses.CpFraction : 0f;
            Label(new Rect(obj.x + 8f * scale, obj.y + 4f * scale, 90f * scale, 20f * scale), "POST", small);
            Rect bar = new Rect(obj.x + 100f * scale, obj.y + 8f * scale, 220f * scale, 12f * scale);
            Fill(bar, new Color(0.2f, 0.08f, 0.08f, 0.9f));
            Fill(new Rect(bar.x, bar.y, bar.width * frac, bar.height), frac < 0.35f ? ArtPalette.Alert : ArtPalette.Hud);

            Rect bottom = new Rect(0f, Screen.height - 124f * scale, Screen.width, 124f * scale);
            Panel(bottom);
            Label(new Rect(16f * scale, bottom.y + 10f * scale, 180f * scale, 28f * scale), "SUP " + Mathf.FloorToInt(root.supplies).ToString("000"), text);
            if (Button(new Rect(16f * scale, bottom.y + 40f * scale, 70f * scale, 28f * scale), "HOLD", false, delegate { if (root.army != null) root.army.SetStance(Stance.Hold); })) { }
            if (Button(new Rect(90f * scale, bottom.y + 40f * scale, 78f * scale, 28f * scale), "CHASE", false, delegate { if (root.army != null) root.army.SetStance(Stance.Chase); })) { }
            if (Button(new Rect(172f * scale, bottom.y + 40f * scale, 70f * scale, 28f * scale), "A-MOV", false, delegate { if (root.army != null) root.army.SetStance(Stance.AttackMove); })) { }
            Button(new Rect(16f * scale, bottom.y + 74f * scale, 70f * scale, 28f * scale), "RAISE", root.build != null && root.build.mode == BuildMode.Raise, delegate { root.build.mode = BuildMode.Raise; });
            Button(new Rect(90f * scale, bottom.y + 74f * scale, 70f * scale, 28f * scale), "LOWER", root.build != null && root.build.mode == BuildMode.Lower, delegate { root.build.mode = BuildMode.Lower; });

            int faction = root.meta != null ? FactionCatalog.Active() : 0;
            float gunHp, gunRange, gunDamage, gunInterval;
            int gunCost;
            FactionCatalog.TurretStats(faction, out gunHp, out gunRange, out gunDamage, out gunInterval, out gunCost);
            float x1 = 250f * scale;
            float y1 = bottom.y + 14f * scale;
            x1 = Tool(x1, y1, 108f, "WALL  " + FactionCatalog.WallCost(faction), root.build != null && root.build.mode == BuildMode.Wall, delegate { root.build.mode = BuildMode.Wall; });
            x1 = Tool(x1, y1, 108f, "UPGR  " + FactionCatalog.UpgradeCost(faction), root.build != null && root.build.mode == BuildMode.Upgrade, delegate { root.build.mode = BuildMode.Upgrade; });
            x1 = Tool(x1, y1, 108f, "GUN  " + gunCost, root.build != null && root.build.mode == BuildMode.Turret, delegate { root.build.mode = BuildMode.Turret; });
            if (FactionCatalog.AllowsCannon(faction))
            {
                float cannonHp, cannonRange, cannonDamage, cannonInterval;
                int cannonCost;
                FactionCatalog.CannonStats(faction, out cannonHp, out cannonRange, out cannonDamage, out cannonInterval, out cannonCost);
                x1 = Tool(x1, y1, 124f, "CANNON  " + cannonCost, root.build != null && root.build.mode == BuildMode.Cannon, delegate { root.build.mode = BuildMode.Cannon; });
            }
            float x2 = 250f * scale;
            float y2 = bottom.y + 56f * scale;
            if (FactionCatalog.Allows(faction, ProducerKind.Barracks))
                x2 = Tool(x2, y2, 150f, "BARRACKS  " + FactionCatalog.ProducerCost(faction, ProducerKind.Barracks), root.build != null && root.build.mode == BuildMode.Barracks, delegate { root.build.mode = BuildMode.Barracks; });
            if (FactionCatalog.Allows(faction, ProducerKind.Airport))
            {
                string airName = FactionCatalog.ProducerName(faction, ProducerKind.Airport);
                x2 = Tool(x2, y2, 150f, airName + "  " + FactionCatalog.ProducerCost(faction, ProducerKind.Airport), root.build != null && root.build.mode == BuildMode.Airport, delegate { root.build.mode = BuildMode.Airport; });
            }
            if (FactionCatalog.Allows(faction, ProducerKind.Plant))
                x2 = Tool(x2, y2, 130f, "PLANT  " + FactionCatalog.ProducerCost(faction, ProducerKind.Plant), root.build != null && root.build.mode == BuildMode.Plant, delegate { root.build.mode = BuildMode.Plant; });
            x2 = Tool(x2, y2, 78f, "CLEAR", root.build != null && root.build.mode == BuildMode.Clear, delegate { root.build.mode = BuildMode.Clear; });
            x2 = Tool(x2, y2, 78f, "DITCH", root.build != null && root.build.mode == BuildMode.Ditch, delegate { root.build.mode = BuildMode.Ditch; });
            x2 = Tool(x2, y2, 72f, "MINE", root.build != null && root.build.mode == BuildMode.Mine, delegate { root.build.mode = BuildMode.Mine; });
            Tool(x2, y2, 72f, "SLOW", root.build != null && root.build.mode == BuildMode.Slow, delegate { root.build.mode = BuildMode.Slow; });
            DrawQueue(root);

            Rect drone = new Rect(Screen.width - 208f * scale, Screen.height - 124f * scale - 188f * scale, 196f * scale, 176f * scale);
            Panel(drone);
            Label(new Rect(drone.x + 8f * scale, drone.y + 4f * scale, 80f * scale, 18f * scale), "DRONE", small);
            if (mini != null)
            {
                GUI.color = new Color(0.95f, 0.78f, 0.48f, 1f);
                GUI.DrawTexture(new Rect(drone.x + 8f * scale, drone.y + 24f * scale, drone.width - 16f * scale, drone.height - 32f * scale), mini);
                GUI.color = Color.white;
            }

            if (Time.time < bannerUntil && !string.IsNullOrEmpty(banner))
            {
                float w = 280f * scale;
                Rect mid = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.28f, w, 64f * scale);
                Panel(mid);
                big.alignment = TextAnchor.MiddleCenter;
                Label(mid, banner, big);
                big.alignment = TextAnchor.UpperLeft;
            }

            if (frac < 0.35f)
                Fill(new Rect(0f, 0f, Screen.width, 6f * scale), new Color(0.7f, 0.15f, 0.1f, 0.7f));
        }

        void DrawMenu()
        {
            GameRoot root = GameRoot.I;
            MetaProgress meta = root.meta;
            Rect card = new Rect((Screen.width - 460f * scale) * 0.5f, (Screen.height - 700f * scale) * 0.5f, 460f * scale, 700f * scale);
            Panel(card);
            big.alignment = TextAnchor.MiddleCenter;
            Label(new Rect(card.x, card.y + 18f * scale, card.width, 48f * scale), "YONKERS", big);
            big.alignment = TextAnchor.UpperLeft;
            small.alignment = TextAnchor.MiddleCenter;
            string faction = meta.HasProfile ? FactionCatalog.Name(meta.faction) : "HOLD THE FARM";
            Color old = small.normal.textColor;
            if (meta.HasProfile) small.normal.textColor = FactionCatalog.Color(meta.faction);
            Label(new Rect(card.x, card.y + 68f * scale, card.width, 22f * scale), faction, small);
            small.normal.textColor = old;
            small.alignment = TextAnchor.UpperLeft;
            Label(new Rect(card.x + 24f * scale, card.y + 100f * scale, card.width - 40f, 22f * scale), "SCRAP " + meta.scrap + "    BEST WAVE " + meta.bestWave + "    RUNS " + meta.runs, text);

            int supplyCost = GameConfig.PerkCost(meta.supplyRank);
            string supply = meta.supplyRank >= 3 ? "SUPPLY RESERVES   MAX" : "SUPPLY RESERVES   " + meta.supplyRank + "/3    " + supplyCost + " SCRAP";
            if (Button(new Rect(card.x + 24f * scale, card.y + 150f * scale, card.width - 48f * scale, 54f * scale), supply, false, null))
                root.BuySupply();
            Label(new Rect(card.x + 24f * scale, card.y + 208f * scale, card.width - 40f, 20f * scale), "+25 supplies at the start of each run", small);

            int gunCost = GameConfig.PerkCost(meta.gunneryRank);
            string guns = meta.gunneryRank >= 3 ? "GUNNERY DRILLS   MAX" : "GUNNERY DRILLS   " + meta.gunneryRank + "/3    " + gunCost + " SCRAP";
            if (Button(new Rect(card.x + 24f * scale, card.y + 246f * scale, card.width - 48f * scale, 54f * scale), guns, false, null))
                root.BuyGunnery();
            Label(new Rect(card.x + 24f * scale, card.y + 304f * scale, card.width - 40f, 20f * scale), "+15% rifle, plane, gun, and cannon damage", small);
            SkillButton(root, card, 332f, "eng", "ENGINEERING", meta.engRank, "Walls take more damage");
            SkillButton(root, card, 390f, "air", "AIR WING", meta.airRank, "Planes carry more fuel");
            SkillButton(root, card, 448f, "scout", "SCOUTING", meta.scoutRank, "Wider vision");
            SkillButton(root, card, 506f, "log", "LOGISTICS", meta.logisticsRank, "Faster training");

            if (Button(new Rect(card.x + 24f * scale, card.y + 572f * scale, card.width - 48f * scale, 48f * scale), "DEPLOY", true, null))
                root.StartRun();
            if (Button(new Rect(card.x + 24f * scale, card.y + 628f * scale, card.width - 48f * scale, 36f * scale), "MAIN MENU", false, null))
                root.OpenMain();
            Label(new Rect(card.x + 24f * scale, card.y + 668f * scale, card.width - 40f, 28f * scale),
                "Any branch can be taken. Scrap is kept after a fall.", small);
        }

        void SkillButton(GameRoot root, Rect card, float y, string branch, string title, int rank, string blurb)
        {
            int cost = SkillTree.Cost(rank);
            string label = rank >= 3 ? title + "   MAX" : title + "   " + rank + "/3    " + cost;
            if (Button(new Rect(card.x + 24f * scale, card.y + y * scale, card.width - 48f * scale, 36f * scale), label, false, null))
                root.BuyRank(branch);
            Label(new Rect(card.x + 24f * scale, card.y + (y + 36f) * scale, card.width - 40f, 16f * scale), blurb, small);
        }

        void DrawSplash()
        {
            Rect card = new Rect((Screen.width - 520f * scale) * 0.5f, (Screen.height - 280f * scale) * 0.5f, 520f * scale, 280f * scale);
            Panel(card);
            big.alignment = TextAnchor.MiddleCenter;
            Label(new Rect(card.x, card.y + 36f * scale, card.width, 56f * scale), "YONKERS", big);
            small.alignment = TextAnchor.MiddleCenter;
            Label(new Rect(card.x, card.y + 100f * scale, card.width, 28f * scale), GameVersion.Label, text);
            Label(new Rect(card.x, card.y + 132f * scale, card.width, 22f * scale), "HOLD THE FARM", small);
            if (Button(new Rect(card.x + 80f * scale, card.y + 190f * scale, card.width - 160f * scale, 48f * scale), "CONTINUE", true, null))
                GameRoot.I.OpenMain();
            big.alignment = TextAnchor.UpperLeft;
            small.alignment = TextAnchor.UpperLeft;
        }

        void DrawMain()
        {
            GameRoot root = GameRoot.I;
            Rect card = new Rect((Screen.width - 460f * scale) * 0.5f, (Screen.height - 460f * scale) * 0.5f, 460f * scale, 460f * scale);
            Panel(card);
            big.alignment = TextAnchor.MiddleCenter;
            Label(new Rect(card.x, card.y + 22f * scale, card.width, 52f * scale), "YONKERS", big);
            big.alignment = TextAnchor.UpperLeft;
            small.alignment = TextAnchor.MiddleCenter;
            Label(new Rect(card.x, card.y + 78f * scale, card.width, 22f * scale), "HOLD THE FARM", small);
            small.alignment = TextAnchor.UpperLeft;
            if (!string.IsNullOrEmpty(root.notice))
            {
                Color prev = small.normal.textColor;
                small.normal.textColor = ArtPalette.Alert;
                small.alignment = TextAnchor.MiddleCenter;
                Label(new Rect(card.x, card.y + 104f * scale, card.width, 20f * scale), root.notice, small);
                small.normal.textColor = prev;
                small.alignment = TextAnchor.UpperLeft;
            }
            if (Button(new Rect(card.x + 40f * scale, card.y + 140f * scale, card.width - 80f * scale, 52f * scale), "NEW GAME", true, null))
                root.BeginNewGame();
            bool canLoad = root.meta != null && root.meta.HasProfile && MetaProgress.FileExists();
            if (Button(new Rect(card.x + 40f * scale, card.y + 206f * scale, card.width - 80f * scale, 52f * scale), canLoad ? "LOAD GAME" : "LOAD GAME", false, null))
                root.LoadGame();
            if (Button(new Rect(card.x + 40f * scale, card.y + 272f * scale, card.width - 80f * scale, 52f * scale), "SETTINGS", false, null))
                root.OpenSettings();
            small.alignment = TextAnchor.MiddleCenter;
            Label(new Rect(card.x, card.y + 360f * scale, card.width, 24f * scale), GameVersion.Label, small);
            Label(new Rect(card.x, card.y + 386f * scale, card.width, 40f * scale), canLoad ? FactionCatalog.Name(root.meta.faction) + "  SAVED" : "NO SAVED GAME", small);
            small.alignment = TextAnchor.UpperLeft;
        }

        void DrawFactions()
        {
            GameRoot root = GameRoot.I;
            Rect card = new Rect((Screen.width - 520f * scale) * 0.5f, (Screen.height - 460f * scale) * 0.5f, 520f * scale, 460f * scale);
            Panel(card);
            big.alignment = TextAnchor.MiddleCenter;
            Label(new Rect(card.x, card.y + 16f * scale, card.width, 48f * scale), "FACTION", big);
            big.alignment = TextAnchor.UpperLeft;
            small.alignment = TextAnchor.MiddleCenter;
            Label(new Rect(card.x, card.y + 64f * scale, card.width, 22f * scale), "CHOOSE ONE FOR THIS SAVE", small);
            small.alignment = TextAnchor.UpperLeft;
            for (int i = 0; i < FactionCatalog.Count; i++)
            {
                int index = i;
                Rect row = new Rect(card.x + 28f * scale, card.y + 104f * scale + i * 96f * scale, card.width - 56f * scale, 44f * scale);
                if (Button(row, FactionCatalog.Name(i) + "   " + FactionCatalog.RoleName(i), false, null))
                    root.ChooseFaction(index);
                Fill(new Rect(row.x + 6f * scale, row.y + 8f * scale, 8f * scale, row.height - 16f * scale), FactionCatalog.Color(i));
                small.alignment = TextAnchor.MiddleCenter;
                Label(new Rect(row.x, row.y + row.height + 2f * scale, row.width, 20f * scale), FactionCatalog.Blurb(i), small);
                small.alignment = TextAnchor.UpperLeft;
            }
            if (Button(new Rect(card.x + 28f * scale, card.y + card.height - 52f * scale, 140f * scale, 36f * scale), "BACK", false, null))
                root.OpenMain();
        }

        void DrawMaps()
        {
            GameRoot root = GameRoot.I;
            Rect card = new Rect((Screen.width - 560f * scale) * 0.5f, (Screen.height - 520f * scale) * 0.5f, 560f * scale, 520f * scale);
            Panel(card);
            big.alignment = TextAnchor.MiddleCenter;
            Label(new Rect(card.x, card.y + 14f * scale, card.width, 44f * scale), "MAP", big);
            big.alignment = TextAnchor.UpperLeft;
            small.alignment = TextAnchor.MiddleCenter;
            Label(new Rect(card.x, card.y + 58f * scale, card.width, 22f * scale), "A NEW FIELD EACH RUN", small);
            small.alignment = TextAnchor.UpperLeft;
            string[] names = { "FARMLAND", "HILLS", "FLOODED SWAMP", "BOTTLENECK" };
            string[] blurbs =
            {
                "Open crops and dirt roads.",
                "Low ridges with walkable slopes.",
                "Shallow water. Less ground to build on.",
                "A ridge with four gaps."
            };
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                Rect row = new Rect(card.x + 28f * scale, card.y + 96f * scale + i * 86f * scale, card.width - 56f * scale, 44f * scale);
                if (Button(row, names[i], false, null))
                    root.BeginPlacement(index);
                small.alignment = TextAnchor.MiddleCenter;
                Label(new Rect(row.x, row.y + row.height + 2f * scale, row.width, 20f * scale), blurbs[i], small);
                small.alignment = TextAnchor.UpperLeft;
            }
            if (Button(new Rect(card.x + 28f * scale, card.y + card.height - 52f * scale, 140f * scale, 36f * scale), "BACK", false, null))
                root.BeginNewGame();
        }

        void DrawPlace()
        {
            GameRoot root = GameRoot.I;
            Rect bar = new Rect(12f * scale, 12f * scale, Screen.width - 24f * scale, 92f * scale);
            Panel(bar);
            string name = "FARMLAND";
            if (root.pendingPreset == MapPreset.Hills) name = "HILLS";
            else if (root.pendingPreset == MapPreset.Swamp) name = "FLOODED SWAMP";
            else if (root.pendingPreset == MapPreset.Bottleneck) name = "BOTTLENECK";
            Label(new Rect(bar.x + 16f * scale, bar.y + 8f * scale, 280f * scale, 28f * scale), name, text);
            Label(new Rect(bar.x + 16f * scale, bar.y + 36f * scale, bar.width - 360f * scale, 44f * scale),
                "Click dry ground. That spot becomes the center, and the post is built there.\n" + root.notice, small);
            if (Button(new Rect(bar.xMax - 280f * scale, bar.y + 24f * scale, 140f * scale, 44f * scale), "REROLL", true, null))
                root.RerollMap();
            if (Button(new Rect(bar.xMax - 130f * scale, bar.y + 24f * scale, 110f * scale, 44f * scale), "BACK", false, null))
            {
                root.notice = "";
                root.phase = RunPhase.MapSelect;
            }
        }

        void DrawSettings()
        {
            GameRoot root = GameRoot.I;
            Rect card = new Rect((Screen.width - 460f * scale) * 0.5f, (Screen.height - 420f * scale) * 0.5f, 460f * scale, 420f * scale);
            Panel(card);
            big.alignment = TextAnchor.MiddleCenter;
            Label(new Rect(card.x, card.y + 16f * scale, card.width, 48f * scale), "SETTINGS", big);
            big.alignment = TextAnchor.UpperLeft;
            Label(new Rect(card.x + 32f * scale, card.y + 90f * scale, card.width - 64f, 22f * scale), "VOLUME  " + Mathf.RoundToInt(root.meta.volume * 100f), text);
            float next = GUI.HorizontalSlider(new Rect(card.x + 32f * scale, card.y + 124f * scale, card.width - 64f * scale, 24f * scale), root.meta.volume, 0.05f, 1f);
            if (Mathf.Abs(next - root.meta.volume) > 0.001f)
            {
                root.meta.volume = next;
                root.meta.data.volumeSet = 1;
                root.ApplyAudio();
            }
            if (Event.current.type == EventType.MouseUp)
                root.meta.Save();
            string edge = root.meta.edgeOff == 0 ? "EDGE SCROLL   ON" : "EDGE SCROLL   OFF";
            if (Button(new Rect(card.x + 32f * scale, card.y + 160f * scale, card.width - 64f * scale, 36f * scale), edge, root.meta.edgeOff == 0, null))
            {
                root.meta.edgeOff = root.meta.edgeOff == 0 ? 1 : 0;
                root.meta.Save();
            }
            string fog = root.meta.fogOff == 0 ? "FOG OF WAR   ON" : "FOG OF WAR   OFF";
            if (Button(new Rect(card.x + 32f * scale, card.y + 204f * scale, card.width - 64f * scale, 36f * scale), fog, root.meta.fogOff == 0, null))
            {
                root.meta.fogOff = root.meta.fogOff == 0 ? 1 : 0;
                root.meta.Save();
            }
            Label(new Rect(card.x + 32f * scale, card.y + 248f * scale, card.width - 64f, 36f * scale), "M mutes during a fight.", small);
            if (Button(new Rect(card.x + 32f * scale, card.y + 300f * scale, card.width - 64f * scale, 48f * scale), "BACK", true, null))
                root.OpenMain();
        }

        void DrawEnd()
        {
            GameRoot root = GameRoot.I;
            bool won = root.phase == RunPhase.Victory;
            Rect card = new Rect((Screen.width - 440f * scale) * 0.5f, (Screen.height - 300f * scale) * 0.5f, 440f * scale, 300f * scale);
            Panel(card);
            big.alignment = TextAnchor.MiddleCenter;
            big.normal.textColor = won ? ArtPalette.Hud : ArtPalette.Alert;
            Label(new Rect(card.x, card.y + 16f * scale, card.width, 50f * scale), won ? "BLOCK HELD" : "OVERRUN", big);
            big.normal.textColor = ArtPalette.Hud;
            big.alignment = TextAnchor.UpperLeft;
            small.alignment = TextAnchor.MiddleCenter;
            Label(new Rect(card.x, card.y + 78f * scale, card.width, 60f * scale),
                "WAVE " + root.horde.WavesStarted + "    KILLS " + root.kills + "\nSCRAP +" + root.scrapEarned, text);
            small.alignment = TextAnchor.UpperLeft;
            if (Button(new Rect(card.x + 24f * scale, card.y + 180f * scale, card.width - 48f * scale, 48f * scale), "RETURN", true, null))
                root.ReturnToMenu();
        }

        static Rect QueueRect(float s)
        {
            if (GameRoot.I == null || GameRoot.I.selected == null) return new Rect(0f, 0f, 0f, 0f);
            bool command = GameRoot.I.defenses != null && GameRoot.I.selected == GameRoot.I.defenses.command;
            if (GameRoot.I.selected.producer == ProducerKind.None && !command) return new Rect(0f, 0f, 0f, 0f);
            return new Rect(250f * s, Screen.height - 124f * s - 220f * s, 520f * s, 210f * s);
        }

        float Tech(GameRoot root, float x, float y, int bit, int cost, string name)
        {
            bool owned = (root.tech & bit) != 0;
            string label = owned ? name + " OK" : name + " " + cost;
            Tool(x, y, 110f, label, owned, delegate { if (!owned) root.Research(bit, cost); });
            return x + 116f * scale;
        }

        float Tool(float x, float y, float w, string label, bool on, System.Action action)
        {
            Button(new Rect(x, y, w * scale, 36f * scale), label, on, action);
            return x + (w + 6f) * scale;
        }

        void DrawQueue(GameRoot root)
        {
            bool commandPad = root.defenses != null && root.selected == root.defenses.command;
            if (root.selected == null || (root.selected.producer == ProducerKind.None && !commandPad)) return;
            Rect card = QueueRect(scale);
            Panel(card);
            int faction = FactionCatalog.Active();
            bool basePad = root.defenses != null && root.selected == root.defenses.command;
            string title = basePad && root.selected.producer != ProducerKind.None ? "BASE FLIGHT" : basePad ? "COMMAND" : FactionCatalog.ProducerName(faction, root.selected.producer);
            Label(new Rect(card.x + 12f * scale, card.y + 8f * scale, card.width - 20f, 22f * scale), title, text);
            if (root.selected == root.defenses.command)
            {
                float rx = card.x + 12f * scale;
                float ry = card.y + 122f * scale;
                rx = Tech(root, rx, ry, 1, 40, "WALLS");
                rx = Tech(root, rx, ry, 2, 48, "RANGE");
                rx = Tech(root, rx, ry, 4, 55, "HANGAR");
                Tech(root, rx, ry, 8, 42, "TRAIN");
            }
            if (root.selected.producer == ProducerKind.Plant)
            {
                UnitKind next = root.selected.plantStep % 2 == 0 ? UnitKind.Tank : UnitKind.Artillery;
                string state = root.selected.queue.Count == 0 ? "WAITING ON SUPPLIES" : "BUILDING " + FactionCatalog.UnitName(next);
                Label(new Rect(card.x + 12f * scale, card.y + 40f * scale, card.width - 20f, 22f * scale), state, small);
                Label(new Rect(card.x + 12f * scale, card.y + 68f * scale, card.width - 20f, 40f * scale), "Spawns tanks and guns on its own.", small);
                return;
            }
            float bx = card.x + 12f * scale;
            float by = card.y + 40f * scale;
            if (FactionCatalog.Accepts(faction, root.selected.producer, UnitKind.Rifle))
                bx = Tool(bx, by, 120f, "RIFLE  " + FactionCatalog.Cost(faction, UnitKind.Rifle), false, delegate { root.Enqueue(UnitKind.Rifle); });
            if (FactionCatalog.Accepts(faction, root.selected.producer, UnitKind.Scout))
                bx = Tool(bx, by, 120f, "SCOUT  " + FactionCatalog.Cost(faction, UnitKind.Scout), false, delegate { root.Enqueue(UnitKind.Scout); });
            if (FactionCatalog.Accepts(faction, root.selected.producer, UnitKind.Gunship))
                bx = Tool(bx, by, 140f, "GUNSHIP  " + FactionCatalog.Cost(faction, UnitKind.Gunship), false, delegate { root.Enqueue(UnitKind.Gunship); });
            if (FactionCatalog.Accepts(faction, root.selected.producer, UnitKind.Fighter))
                bx = Tool(bx, by, 130f, "FIGHTER  " + FactionCatalog.Cost(faction, UnitKind.Fighter), false, delegate { root.Enqueue(UnitKind.Fighter); });
            if (FactionCatalog.Accepts(faction, root.selected.producer, UnitKind.Mortar))
                bx = Tool(bx, by, 130f, "MORTAR  " + FactionCatalog.Cost(faction, UnitKind.Mortar), false, delegate { root.Enqueue(UnitKind.Mortar); });
            if (FactionCatalog.Accepts(faction, root.selected.producer, UnitKind.Engineer))
                bx = Tool(bx, by, 140f, "ENGINEER  " + FactionCatalog.Cost(faction, UnitKind.Engineer), false, delegate { root.Enqueue(UnitKind.Engineer); });
            if (FactionCatalog.Accepts(faction, root.selected.producer, UnitKind.Bomber))
                bx = Tool(bx, by, 130f, "BOMBER  " + FactionCatalog.Cost(faction, UnitKind.Bomber), false, delegate { root.Enqueue(UnitKind.Bomber); });
            string auto = root.selected.auto ? "AUTO ON" : "AUTO OFF";
            Tool(card.x + 12f * scale, card.y + 86f * scale, 110f, auto, root.selected.auto, delegate
            {
                root.selected.auto = !root.selected.auto;
                if (root.selected.auto && root.selected.queue.Count > 0)
                    root.selected.autoKind = root.selected.queue[root.selected.queue.Count - 1];
            });
            string line = "IN LINE  " + root.selected.queue.Count;
            if (root.selected.queue.Count > 0)
            {
                float need = FactionCatalog.TrainTime(faction, root.selected.queue[0]);
                float left = Mathf.Max(0f, need - root.selected.train);
                line += "    " + FactionCatalog.UnitName(root.selected.queue[0]) + "  " + Mathf.CeilToInt(left) + "s";
            }
            string hint = root.selected.producer == ProducerKind.Airport
                ? "Planes launch on their own."
                : "Soldiers step out of the barracks.";
            Label(new Rect(card.x + 12f * scale, card.y + 88f * scale, card.width - 20f, 48f * scale), line + "\n" + hint, small);
        }

        bool Button(Rect rect, string label, bool on, System.Action action)
        {
            Fill(rect, on ? new Color(0.28f, 0.33f, 0.16f, 0.95f) : new Color(0.09f, 0.1f, 0.08f, 0.94f));
            Fill(new Rect(rect.x, rect.y, rect.width, 2f), ArtPalette.HudDim);
            small.alignment = TextAnchor.MiddleCenter;
            Label(rect, label, small);
            small.alignment = TextAnchor.UpperLeft;
            bool hit = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            if (hit && action != null) action();
            return hit;
        }

        void Panel(Rect rect)
        {
            Fill(rect, new Color(0.03f, 0.04f, 0.03f, 0.8f));
            Fill(new Rect(rect.x, rect.y, rect.width, 2f * scale), ArtPalette.HudDim);
        }

        void Label(Rect rect, string value, GUIStyle style)
        {
            GUI.Label(rect, value, style);
        }

        void Fill(Rect rect, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, pixel);
            GUI.color = prev;
        }

        Rect R(float x, float y, float w, float h)
        {
            return new Rect(x * scale, y * scale, w * scale, h * scale);
        }

        static string Clock(float seconds)
        {
            int s = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
        }

        void Ensure()
        {
            if (pixel == null)
            {
                pixel = new Texture2D(1, 1);
                pixel.SetPixel(0, 0, Color.white);
                pixel.Apply();
            }
            if (text != null) return;
            Font font = null;
            try { font = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Courier New" }, 16); }
            catch { font = null; }
            text = new GUIStyle(GUI.skin.label);
            small = new GUIStyle(GUI.skin.label);
            big = new GUIStyle(GUI.skin.label);
            if (font != null)
            {
                text.font = font;
                small.font = font;
                big.font = font;
            }
            text.normal.textColor = ArtPalette.Hud;
            small.normal.textColor = ArtPalette.HudDim;
            big.normal.textColor = ArtPalette.Hud;
        }
    }
}

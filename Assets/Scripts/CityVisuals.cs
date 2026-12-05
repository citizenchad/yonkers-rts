using System.Collections.Generic;
using UnityEngine;

namespace Yonkers
{
    public class CityVisuals : MonoBehaviour
    {
        static readonly int[] Trees =
        {
            3, 8, 7, 5, 5, 12, 8, 32, 4, 37, 9, 40,
            28, 6, 32, 10, 33, 31, 27, 37, 31, 41,
            14, 5, 22, 8, 14, 38, 23, 40
        };

        public void Build(GridBoard board)
        {
            var root = new GameObject("Farm");
            root.transform.SetParent(transform, false);

            Texture2D grassTex = Speckle(new Color(0.24f, 0.32f, 0.14f), new Color(0.16f, 0.22f, 0.09f), new Color(0.34f, 0.30f, 0.14f));
            Texture2D dirtTex = Speckle(new Color(0.36f, 0.26f, 0.16f), new Color(0.24f, 0.16f, 0.10f), new Color(0.48f, 0.36f, 0.20f));
            Texture2D cropTex = Rows(new Color(0.55f, 0.48f, 0.16f), new Color(0.28f, 0.18f, 0.10f));
            var grass = Textured(grassTex, new Vector2(10f, 12f));
            var dirt = Textured(dirtTex, new Vector2(6f, 2f));
            var crop = Textured(cropTex, new Vector2(4f, 4f));
            var yard = Textured(dirtTex, new Vector2(3f, 3f));
            var wood = ProcMesh.MakeLit(new Color(0.34f, 0.24f, 0.14f), 0.02f, 0.12f);
            var barn = ProcMesh.MakeLit(new Color(0.48f, 0.16f, 0.12f), 0.04f, 0.16f);
            var canopy = ProcMesh.MakeLit(new Color(0.18f, 0.28f, 0.12f), 0.02f, 0.08f);
            var wheat = ProcMesh.MakeLit(new Color(0.72f, 0.62f, 0.22f), 0.02f, 0.1f);
            var hay = ProcMesh.MakeLit(new Color(0.62f, 0.48f, 0.18f), 0.02f, 0.1f);

            Quad(root.transform, "Ground", grass, new Vector3(18f, 0f, 22f), new Vector3(40f, 1f, 48f));
            Field(root.transform, crop, wheat, 1f, 15f, 1f, 13f, 11);
            Field(root.transform, crop, wheat, 20f, 35f, 1f, 13f, 17);
            Field(root.transform, crop, wheat, 1f, 15f, 30f, 43f, 23);
            Field(root.transform, crop, wheat, 20f, 35f, 30f, 43f, 29);

            Quad(root.transform, "RoadNS", dirt, new Vector3(18f, 0.03f, 7f), new Vector3(4f, 1f, 14f));
            Quad(root.transform, "RoadNS2", dirt, new Vector3(18f, 0.03f, 36.5f), new Vector3(4f, 1f, 15f));
            Quad(root.transform, "RoadEW", dirt, new Vector3(5f, 0.03f, 22f), new Vector3(10f, 1f, 4.2f));
            Quad(root.transform, "RoadEW2", dirt, new Vector3(31f, 0.03f, 22f), new Vector3(10f, 1f, 4.2f));
            Quad(root.transform, "Yard", yard,
                new Vector3((GameConfig.BuildMinX + GameConfig.BuildMaxX + 1) * 0.5f, 0.04f, (GameConfig.BuildMinZ + GameConfig.BuildMaxZ + 1) * 0.5f),
                new Vector3(GameConfig.BuildMaxX - GameConfig.BuildMinX + 1.4f, 1f, GameConfig.BuildMaxZ - GameConfig.BuildMinZ + 1.4f));

            var posts = new List<ProcMesh.Stamp>();
            var rails = new List<ProcMesh.Stamp>();
            FenceRow(board, posts, rails, true, 14, 2, 33);
            FenceRow(board, posts, rails, true, 29, 2, 33);
            FenceRow(board, posts, rails, false, 10, 2, 41);
            FenceRow(board, posts, rails, false, 25, 2, 41);
            DropBake(root.transform, "FencePosts", wood, posts);
            DropBake(root.transform, "FenceRails", wood, rails);

            var trunk = ProcMesh.MakeLit(new Color(0.28f, 0.18f, 0.1f), 0.05f, 0.1f);
            for (int i = 0; i < Trees.Length; i += 2)
            {
                int x = Trees[i];
                int z = Trees[i + 1];
                if (board.InBuildZone(x, z)) continue;
                board.BlockStatic(x, z);
                var t = ProcMesh.Visual(ProcMesh.TreeMesh(), canopy, root.transform, Vector3.zero, 1f);
                t.transform.position = board.Center(x, z);
                t.transform.localScale = Vector3.one * (0.85f + (Hash(x, z) % 5) * 0.08f);
                var bark = ProcMesh.Visual(ProcMesh.CubeMesh(), trunk, t.transform, new Vector3(0f, 0.7f, 0f), 1f);
                bark.transform.localScale = new Vector3(0.22f, 1.4f, 0.22f);
            }

            Hay(board, root.transform, hay, 8, 11);
            Hay(board, root.transform, hay, 27, 9);
            Hay(board, root.transform, hay, 6, 34);
            Hay(board, root.transform, hay, 29, 33);

            Barn(board, root.transform, barn, wood, 3, 4);
            Silo(board, root.transform, wood, 31, 35);
            Shed(board, root.transform, wood, barn, 30, 4);

            var zoneMat = new Material(Shader.Find("Legacy Shaders/Transparent/Diffuse"));
            if (zoneMat.shader == null) zoneMat = ProcMesh.MakeLit(new Color(0.45f, 0.4f, 0.2f, 0.12f), 0f, 0f);
            zoneMat.color = new Color(0.55f, 0.42f, 0.18f, 0.12f);
            float zw = GameConfig.BuildMaxX - GameConfig.BuildMinX + 1;
            float zd = GameConfig.BuildMaxZ - GameConfig.BuildMinZ + 1;
            Quad(root.transform, "BuildZone", zoneMat,
                new Vector3(GameConfig.BuildMinX + zw * 0.5f, 0.06f, GameConfig.BuildMinZ + zd * 0.5f),
                new Vector3(zw, 1f, zd));

            YardLight(root.transform, new Vector3(12.2f, 0f, 16.2f));
            YardLight(root.transform, new Vector3(23.8f, 0f, 27.4f));
            Smoke(root.transform, new Vector3(5.2f, 3.2f, 6.4f));
            Smoke(root.transform, new Vector3(32.2f, 4.5f, 36.2f));
        }

        static void Field(Transform parent, Material soil, Material wheat, float x0, float x1, float z0, float z1, int seed)
        {
            float w = x1 - x0;
            float d = z1 - z0;
            Quad(parent, "Field", soil, new Vector3((x0 + x1) * 0.5f, 0.02f, (z0 + z1) * 0.5f), new Vector3(w, 1f, d));
            var clumps = new List<ProcMesh.Stamp>();
            for (int i = 0; i < 28; i++)
            {
                float x = x0 + 0.6f + Hash(seed, i) % 1000 / 1000f * (w - 1.2f);
                float z = z0 + 0.6f + Hash(i, seed) % 1000 / 1000f * (d - 1.2f);
                float h = 0.35f + (Hash(seed + i, 3) % 5) * 0.06f;
                clumps.Add(new ProcMesh.Stamp
                {
                    pos = new Vector3(x, h * 0.5f, z),
                    scale = new Vector3(0.18f, h, 0.18f),
                    rot = Quaternion.Euler(0f, (Hash(i, seed) % 80), 0f)
                });
            }
            DropBake(parent, "Wheat", wheat, clumps);
        }

        static void FenceRow(GridBoard board, List<ProcMesh.Stamp> posts, List<ProcMesh.Stamp> rails, bool horizontal, int fixedCoord, int a, int b)
        {
            for (int i = a; i <= b; i++)
            {
                int x = horizontal ? i : fixedCoord;
                int z = horizontal ? fixedCoord : i;
                bool road = (horizontal && x >= 16 && x <= 19) || (!horizontal && z >= 20 && z <= 23);
                bool gap = Hash(x, z) % 5 == 0;
                if (road || gap || board.InBuildZone(x, z)) continue;
                board.BlockStatic(x, z);
                Vector3 p = board.Center(x, z);
                posts.Add(new ProcMesh.Stamp
                {
                    pos = p + Vector3.up * 0.45f,
                    scale = new Vector3(0.1f, 0.9f, 0.1f),
                    rot = Quaternion.identity
                });
                Vector3 rail = horizontal ? new Vector3(0.92f, 0.08f, 0.06f) : new Vector3(0.06f, 0.08f, 0.92f);
                rails.Add(new ProcMesh.Stamp { pos = p + Vector3.up * 0.35f, scale = rail, rot = Quaternion.identity });
                rails.Add(new ProcMesh.Stamp { pos = p + Vector3.up * 0.62f, scale = rail, rot = Quaternion.identity });
            }
        }

        static void Hay(GridBoard board, Transform parent, Material mat, int x, int z)
        {
            if (board.InBuildZone(x, z)) return;
            board.BlockStatic(x, z);
            Vector3 p = board.Center(x, z);
            var a = ProcMesh.Visual(ProcMesh.CubeMesh(), mat, parent, Vector3.zero, 1f);
            a.transform.position = p + new Vector3(0f, 0.28f, 0f);
            a.transform.localScale = new Vector3(0.7f, 0.5f, 0.7f);
            var b = ProcMesh.Visual(ProcMesh.CubeMesh(), mat, parent, Vector3.zero, 1f);
            b.transform.position = p + new Vector3(0.15f, 0.7f, 0.05f);
            b.transform.localScale = new Vector3(0.55f, 0.4f, 0.55f);
        }

        static void Barn(GridBoard board, Transform parent, Material red, Material wood, int x, int z)
        {
            for (int dz = 0; dz < 3; dz++)
                for (int dx = 0; dx < 4; dx++)
                    board.BlockStatic(x + dx, z + dz);
            Vector3 p = new Vector3(x + 2f, 0f, z + 1.5f);
            var body = ProcMesh.Visual(ProcMesh.CubeMesh(), red, parent, Vector3.zero, 1f);
            body.transform.position = p + Vector3.up * 1.15f;
            body.transform.localScale = new Vector3(3.6f, 2.2f, 2.6f);
            var roof = ProcMesh.Visual(ProcMesh.CubeMesh(), wood, parent, Vector3.zero, 1f);
            roof.transform.position = p + Vector3.up * 2.45f;
            roof.transform.localScale = new Vector3(4f, 0.35f, 3f);
            var door = ProcMesh.Visual(ProcMesh.CubeMesh(), wood, parent, Vector3.zero, 1f);
            door.transform.position = p + new Vector3(0f, 0.7f, 1.32f);
            door.transform.localScale = new Vector3(1.1f, 1.3f, 0.08f);
        }

        static void Silo(GridBoard board, Transform parent, Material mat, int x, int z)
        {
            board.BlockStatic(x, z);
            board.BlockStatic(x + 1, z);
            board.BlockStatic(x, z + 1);
            board.BlockStatic(x + 1, z + 1);
            var go = ProcMesh.Visual(ProcMesh.CylinderMesh(), mat, parent, Vector3.zero, 1f);
            go.transform.position = new Vector3(x + 1f, 2.1f, z + 1f);
            go.transform.localScale = new Vector3(1.6f, 2.1f, 1.6f);
            var cap = ProcMesh.Visual(ProcMesh.CubeMesh(), mat, parent, Vector3.zero, 1f);
            cap.transform.position = new Vector3(x + 1f, 4.3f, z + 1f);
            cap.transform.localScale = new Vector3(1.3f, 0.35f, 1.3f);
        }

        static void Shed(GridBoard board, Transform parent, Material wood, Material red, int x, int z)
        {
            board.BlockStatic(x, z);
            board.BlockStatic(x + 1, z);
            var body = ProcMesh.Visual(ProcMesh.CubeMesh(), wood, parent, Vector3.zero, 1f);
            body.transform.position = new Vector3(x + 1f, 0.7f, z + 0.5f);
            body.transform.localScale = new Vector3(2.2f, 1.3f, 1.6f);
            var roof = ProcMesh.Visual(ProcMesh.CubeMesh(), red, parent, Vector3.zero, 1f);
            roof.transform.position = new Vector3(x + 1f, 1.5f, z + 0.5f);
            roof.transform.localScale = new Vector3(2.5f, 0.2f, 1.9f);
        }

        static void YardLight(Transform parent, Vector3 pos)
        {
            var pole = ProcMesh.Visual(ProcMesh.CubeMesh(), ProcMesh.Metal(), parent, Vector3.zero, 1f);
            pole.transform.position = pos + Vector3.up * 1.6f;
            pole.transform.localScale = new Vector3(0.08f, 3.2f, 0.08f);
            var lampMat = ProcMesh.MakeLit(new Color(1f, 0.72f, 0.35f), 0f, 0.4f);
            if (lampMat.HasProperty("_EmissionColor"))
            {
                lampMat.EnableKeyword("_EMISSION");
                lampMat.SetColor("_EmissionColor", new Color(1f, 0.55f, 0.2f) * 1.4f);
            }
            var lamp = ProcMesh.Visual(ProcMesh.CubeMesh(), lampMat, parent, Vector3.zero, 1f);
            lamp.transform.position = pos + Vector3.up * 3.3f;
            lamp.transform.localScale = new Vector3(0.28f, 0.12f, 0.28f);
            var lightGo = new GameObject("YardLight");
            lightGo.transform.SetParent(parent, false);
            lightGo.transform.position = pos + Vector3.up * 3.1f;
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.62f, 0.28f);
            light.range = 9f;
            light.intensity = 1.6f;
            light.shadows = LightShadows.None;
        }

        static void DropBake(Transform parent, string name, Material mat, List<ProcMesh.Stamp> stamps)
        {
            if (stamps == null || stamps.Count == 0) return;
            var go = ProcMesh.Visual(ProcMesh.Bake(stamps), mat, parent, Vector3.zero, 1f);
            go.name = name;
        }

        static Texture2D Speckle(Color a, Color b, Color c)
        {
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    int h = Hash(x, y);
                    Color col = h % 11 == 0 ? c : h % 3 == 0 ? b : a;
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            return tex;
        }

        static Texture2D Rows(Color crop, Color soil)
        {
            var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;
            for (int y = 0; y < 32; y++)
            {
                bool row = (y % 4) >= 1 && (y % 4) <= 2;
                for (int x = 0; x < 32; x++)
                {
                    bool tuft = row && Hash(x, y) % 4 != 0;
                    tex.SetPixel(x, y, tuft ? crop : soil);
                }
            }
            tex.Apply();
            return tex;
        }

        static Material Textured(Texture2D tex, Vector2 tile)
        {
            var mat = ProcMesh.MakeLit(Color.white, 0.02f, 0.08f);
            mat.mainTexture = tex;
            mat.mainTextureScale = tile;
            return mat;
        }

        static void Quad(Transform parent, string name, Material mat, Vector3 pos, Vector3 scale)
        {
            var go = ProcMesh.Visual(ProcMesh.CubeMesh(), mat, parent, Vector3.zero, 1f);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale.x, 0.05f, scale.z);
            var rend = go.GetComponent<Renderer>();
            if (rend != null) rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static void Smoke(Transform parent, Vector3 pos)
        {
            var go = new GameObject("Smoke");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 4.5f;
            main.startSpeed = 0.35f;
            main.startSize = 0.8f;
            main.startColor = new Color(0.22f, 0.18f, 0.16f, 0.22f);
            main.maxParticles = 24;
            var emission = ps.emission;
            emission.rateOverTime = 3f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 6f;
            shape.radius = 0.12f;
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = new ParticleSystem.MinMaxCurve(0f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.7f);
        }

        public static void ApplyAtmosphere(Camera cam)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = ArtPalette.Fog;
            RenderSettings.fogStartDistance = 14f;
            RenderSettings.fogEndDistance = 58f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.28f, 0.20f, 0.22f);
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = ArtPalette.Sky;
            }
            Light sun = null;
            Light[] lights = Object.FindObjectsOfType<Light>();
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional) { sun = lights[i]; break; }
            }
            if (sun == null)
            {
                var go = new GameObject("Sun");
                sun = go.AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            sun.color = ArtPalette.Sun;
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(12f, -42f, 0f);

            var fillGo = new GameObject("Fill");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = ArtPalette.Fill;
            fill.intensity = 0.42f;
            fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(28f, 150f, 0f);

            var bounceGo = new GameObject("Bounce");
            var bounce = bounceGo.AddComponent<Light>();
            bounce.type = LightType.Directional;
            bounce.color = new Color(0.85f, 0.36f, 0.16f);
            bounce.intensity = 0.38f;
            bounce.shadows = LightShadows.None;
            bounce.transform.rotation = Quaternion.Euler(6f, 18f, 0f);
            QualitySettings.antiAliasing = 0;
            QualitySettings.pixelLightCount = 8;
        }

        public static int Hash(int x, int z)
        {
            int n = x * 374761393 + z * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            return n & 0x7fffffff;
        }
    }
}

using UnityEngine;

namespace Yonkers
{
    public class CityVisuals : MonoBehaviour
    {
        static readonly int[] Cars =
        {
            13, 16, 20, 18, 15, 22, 22, 27, 14, 31, 21, 34, 18, 37, 12, 29, 23, 25
        };

        public void Build(GridBoard board)
        {
            var root = new GameObject("City");
            root.transform.SetParent(transform, false);

            var asphalt = ProcMesh.MakeLit(ArtPalette.Asphalt, 0.05f, 0.18f);
            var sidewalk = ProcMesh.MakeLit(ArtPalette.Sidewalk, 0.02f, 0.08f);
            var mark = ProcMesh.MakeLit(new Color(0.75f, 0.75f, 0.7f), 0f, 0.05f);
            var taxi = ProcMesh.MakeLit(ArtPalette.Taxi, 0.1f, 0.3f);
            var darkCar = ProcMesh.MakeLit(new Color(0.12f, 0.13f, 0.15f), 0.2f, 0.25f);
            var busMat = ProcMesh.MakeLit(new Color(0.18f, 0.22f, 0.28f), 0.15f, 0.2f);
            Texture2D windows = MakeWindows();
            var facade = ProcMesh.MakeLit(Color.white, 0.02f, 0.08f);
            facade.mainTexture = windows;
            if (facade.HasProperty("_EmissionColor"))
            {
                facade.EnableKeyword("_EMISSION");
                facade.SetTexture("_EmissionMap", windows);
                facade.SetColor("_EmissionColor", new Color(0.85f, 0.55f, 0.22f));
            }
            var roof = ProcMesh.MakeLit(ArtPalette.Roof, 0.05f, 0.1f);

            Quad(root.transform, "Avenue", asphalt,
                new Vector3((GameConfig.StreetMinX + GameConfig.StreetMaxX + 1) * 0.5f, 0.02f, GameConfig.Height * 0.5f),
                new Vector3(GameConfig.StreetMaxX - GameConfig.StreetMinX + 1, 1f, GameConfig.Height));

            Quad(root.transform, "WestWalk", sidewalk,
                new Vector3(10.5f, 0.05f, GameConfig.Height * 0.5f),
                new Vector3(1f, 1f, GameConfig.Height));
            Quad(root.transform, "EastWalk", sidewalk,
                new Vector3(25.5f, 0.05f, GameConfig.Height * 0.5f),
                new Vector3(1f, 1f, GameConfig.Height));

            Quad(root.transform, "CrossWest", asphalt,
                new Vector3(5f, 0.03f, 21.5f), new Vector3(10f, 1f, 5f));
            Quad(root.transform, "CrossEast", asphalt,
                new Vector3(31f, 0.03f, 21.5f), new Vector3(10f, 1f, 5f));

            for (int z = 14; z < 40; z += 3)
            {
                Quad(root.transform, "Lane", mark,
                    new Vector3(18f, 0.04f, z + 0.5f),
                    new Vector3(0.12f, 1f, 1.1f));
            }

            BuildSide(root.transform, facade, roof, 0, 9, true);
            BuildSide(root.transform, facade, roof, 26, 35, false);
            Prop(root.transform, roof, new Vector3(10.15f, 0.35f, 8f), new Vector3(0.7f, 0.55f, 0.7f));
            Prop(root.transform, roof, new Vector3(25.85f, 0.4f, 15f), new Vector3(0.9f, 0.7f, 0.55f));
            Prop(root.transform, darkCar, new Vector3(10.2f, 0.3f, 33f), new Vector3(0.8f, 0.4f, 1.5f));

            for (int i = 0; i < Cars.Length; i += 2)
            {
                int x = Cars[i];
                int z = Cars[i + 1];
                board.BlockStatic(x, z);
                DropCar(root.transform, board.Center(x, z), i % 4 == 0 ? taxi : darkCar, 18f * (i % 5));
            }

            for (int x = 11; x <= 14; x++)
            {
                board.BlockStatic(x, 21);
                board.BlockStatic(x, 20);
            }
            var bus = ProcMesh.Visual(ProcMesh.CubeMesh(), busMat, root.transform, Vector3.zero, 1f);
            bus.name = "Bus";
            bus.transform.position = new Vector3(13f, 0.7f, 21f);
            bus.transform.localScale = new Vector3(4f, 1.3f, 1.7f);

            for (int i = 0; i < 4; i++)
            {
                float z = 10f + i * 8f;
                StreetLight(root.transform, new Vector3(10.2f, 0f, z));
                StreetLight(root.transform, new Vector3(25.8f, 0f, z + 3f));
            }

            Smoke(root.transform, new Vector3(4f, 8f, 12f));
            Smoke(root.transform, new Vector3(31f, 11f, 18f));
            Smoke(root.transform, new Vector3(6f, 14f, 34f));
            Smoke(root.transform, new Vector3(29f, 9f, 38f));
            Smoke(root.transform, new Vector3(16f, 0.2f, 28f));

            var zoneMat = new Material(Shader.Find("Legacy Shaders/Transparent/Diffuse"));
            if (zoneMat.shader == null) zoneMat = ProcMesh.MakeLit(new Color(0.4f, 0.45f, 0.2f, 0.18f), 0f, 0f);
            zoneMat.color = new Color(0.45f, 0.5f, 0.22f, 0.16f);
            float zw = GameConfig.StreetMaxX - GameConfig.StreetMinX + 1;
            float zd = GameConfig.BuildMaxZ - GameConfig.BuildMinZ + 1;
            Quad(root.transform, "BuildZone", zoneMat,
                new Vector3(GameConfig.StreetMinX + zw * 0.5f, 0.045f, GameConfig.BuildMinZ + zd * 0.5f),
                new Vector3(zw, 1f, zd));

            var ground = ProcMesh.MakeLit(new Color(0.05f, 0.05f, 0.06f), 0f, 0.05f);
            Quad(root.transform, "Ground", ground, new Vector3(18f, -0.05f, 22f), new Vector3(80f, 1f, 90f));
        }

        static void BuildSide(Transform parent, Material facade, Material roof, int x0, int x1, bool west)
        {
            BuildRow(parent, facade, roof, x0, x1, west, true);
            BuildRow(parent, facade, roof, x0, x1, west, false);
        }

        static void BuildRow(Transform parent, Material facade, Material roof, int x0, int x1, bool west, bool front)
        {
            int span = x1 - x0 + 1;
            int z = 0;
            while (z < GameConfig.Height)
            {
                if (GameConfig.IsCrossBand(z))
                {
                    z++;
                    continue;
                }
                int width = front ? 2 + Hash(x0, z) % 3 : 3 + Hash(x0 + 1, z) % 2;
                int guard = 0;
                while (z + width < GameConfig.Height && GameConfig.IsCrossBand(z + width) && guard++ < 6)
                    width--;
                if (width < 2) { z++; continue; }
                if (z + width > GameConfig.Height) width = GameConfig.Height - z;
                int depth = front ? 3 + Hash(x0 + 3, z) % 3 : 3 + Hash(x0 + 5, z) % 2;
                if (depth > span - 2) depth = span - 2;
                if (depth < 2) depth = 2;
                int floors = front ? 4 + Hash(x0 + 9, z) % 6 : 2 + Hash(x0 + 2, z) % 3;
                if (front && z > 26) floors += 4;
                float h = floors * 0.85f;
                int cellX = front
                    ? (west ? x1 - depth + 1 : x0)
                    : (west ? x0 : x1 - depth + 1);
                float w = depth;
                float d = width;
                float cx = cellX + w * 0.5f;
                float cz = z + d * 0.5f;
                Mesh unused;
                Mesh mesh = ProcMesh.Building(w - 0.15f, h, d - 0.12f, out unused);
                var go = new GameObject(front ? "Frontage" : "Rear");
                go.transform.SetParent(parent, false);
                go.transform.position = new Vector3(cx, 0f, cz);
                var filter = go.AddComponent<MeshFilter>();
                filter.sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = new Material[] { facade, roof };
                int hat = Hash(x0, z + (front ? 4 : 9)) % 5;
                if (hat == 0)
                {
                    var box = ProcMesh.Visual(ProcMesh.CubeMesh(), roof, go.transform, new Vector3(0f, h + 0.35f, 0f), 1f);
                    box.transform.localScale = new Vector3(0.7f, 0.55f, 0.7f);
                }
                else if (hat == 1)
                {
                    var tower = ProcMesh.Visual(ProcMesh.CubeMesh(), roof, go.transform, new Vector3(0.4f, h + 0.7f, -0.2f), 1f);
                    tower.transform.localScale = new Vector3(0.35f, 1.3f, 0.35f);
                }
                else if (front && hat == 2)
                {
                    float face = west ? w * 0.5f + 0.05f : -w * 0.5f - 0.05f;
                    var escape = ProcMesh.Visual(ProcMesh.CubeMesh(), ProcMesh.Metal(), go.transform, new Vector3(face, h * 0.45f, 0f), 1f);
                    escape.transform.localScale = new Vector3(0.12f, 0.7f, d * 0.55f);
                }
                z += width;
            }
        }

        static void Prop(Transform parent, Material mat, Vector3 pos, Vector3 scale)
        {
            var go = ProcMesh.Visual(ProcMesh.CubeMesh(), mat, parent, Vector3.zero, 1f);
            go.transform.position = pos;
            go.transform.localScale = scale;
        }

        static void DropCar(Transform parent, Vector3 pos, Material mat, float yaw)
        {
            var go = ProcMesh.Visual(ProcMesh.CubeMesh(), mat, parent, Vector3.zero, 1f);
            go.name = "Car";
            go.transform.position = pos + Vector3.up * 0.35f;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = new Vector3(0.7f, 0.45f, 1.3f);
        }

        static void StreetLight(Transform parent, Vector3 pos)
        {
            var pole = ProcMesh.Visual(ProcMesh.CubeMesh(), ProcMesh.Metal(), parent, Vector3.zero, 1f);
            pole.transform.position = pos + Vector3.up * 2.2f;
            pole.transform.localScale = new Vector3(0.08f, 4.4f, 0.08f);
            var lampMat = ProcMesh.MakeLit(new Color(1f, 0.75f, 0.4f), 0f, 0.4f);
            if (lampMat.HasProperty("_EmissionColor"))
            {
                lampMat.EnableKeyword("_EMISSION");
                lampMat.SetColor("_EmissionColor", new Color(1f, 0.6f, 0.25f));
            }
            var lamp = ProcMesh.Visual(ProcMesh.CubeMesh(), lampMat, parent, Vector3.zero, 1f);
            lamp.transform.position = pos + new Vector3(0f, 4.5f, 0.4f);
            lamp.transform.localScale = new Vector3(0.35f, 0.12f, 0.7f);
            var lightGo = new GameObject("Lamp");
            lightGo.transform.SetParent(parent, false);
            lightGo.transform.position = pos + Vector3.up * 4.3f;
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.72f, 0.4f);
            light.range = 8f;
            light.intensity = 1.3f;
            light.shadows = LightShadows.None;
        }

        static void Smoke(Transform parent, Vector3 pos)
        {
            var go = new GameObject("Smoke");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 5f;
            main.startSpeed = 0.55f;
            main.startSize = 1.8f;
            main.startColor = new Color(0.18f, 0.18f, 0.2f, 0.28f);
            main.maxParticles = 40;
            var emission = ps.emission;
            emission.rateOverTime = 4f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 8f;
            shape.radius = 0.2f;
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = new ParticleSystem.MinMaxCurve(0f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.8f);
        }

        static void Quad(Transform parent, string name, Material mat, Vector3 pos, Vector3 scale)
        {
            var go = ProcMesh.Visual(ProcMesh.CubeMesh(), mat, parent, Vector3.zero, 1f);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale.x, 0.05f, scale.z);
        }

        public static void ApplyAtmosphere(Camera cam)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = ArtPalette.Fog;
            RenderSettings.fogStartDistance = 18f;
            RenderSettings.fogEndDistance = 70f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.16f, 0.17f, 0.26f);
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
            sun.intensity = 0.85f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(16f, -58f, 0f);

            var fillGo = new GameObject("Fill");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = ArtPalette.Fill;
            fill.intensity = 0.48f;
            fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(22f, 140f, 0f);

            var bounceGo = new GameObject("Bounce");
            var bounce = bounceGo.AddComponent<Light>();
            bounce.type = LightType.Directional;
            bounce.color = new Color(0.55f, 0.28f, 0.16f);
            bounce.intensity = 0.22f;
            bounce.shadows = LightShadows.None;
            bounce.transform.rotation = Quaternion.Euler(8f, 20f, 0f);
            QualitySettings.antiAliasing = 0;
            QualitySettings.pixelLightCount = 6;
        }

        static Texture2D MakeWindows()
        {
            var tex = new Texture2D(32, 64, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;
            var wall = new Color(0.30f, 0.28f, 0.31f);
            var lit = new Color(0.95f, 0.72f, 0.32f);
            var dark = new Color(0.06f, 0.07f, 0.1f);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    bool window = (x % 8) >= 2 && (x % 8) <= 5 && (y % 10) >= 3 && (y % 10) <= 7;
                    bool on = window && Hash(x, y) % 3 == 0;
                    tex.SetPixel(x, y, on ? lit : window ? dark : wall);
                }
            }
            tex.Apply();
            return tex;
        }

        public static int Hash(int x, int z)
        {
            int n = x * 374761393 + z * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            return n & 0x7fffffff;
        }
    }
}

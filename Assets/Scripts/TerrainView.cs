using System.Collections.Generic;
using UnityEngine;

namespace Yonkers
{
    public class TerrainView : MonoBehaviour
    {
        Mesh mesh;
        MeshFilter filter;
        MeshRenderer rend;

        public void Rebuild(GridBoard board)
        {
            if (mesh == null || filter == null)
            {
                mesh = new Mesh();
                mesh.name = "Terrain";
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                var go = new GameObject("Terrain");
                go.transform.SetParent(transform, false);
                filter = go.AddComponent<MeshFilter>();
                rend = go.AddComponent<MeshRenderer>();
                filter.sharedMesh = mesh;
                var shader = Shader.Find("Yonkers/VertexColor");
                if (shader == null) shader = Shader.Find("Diffuse");
                var mat = new Material(shader);
                mat.color = Color.white;
                rend.sharedMaterial = mat;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }

            var verts = new List<Vector3>(8000);
            var cols = new List<Color>(8000);
            var tris = new List<int>(12000);
            int w = GameConfig.Width;
            int h = GameConfig.Height;
            for (int z = 0; z < h; z++)
            {
                for (int x = 0; x < w; x++)
                {
                    float y = board.SurfaceY(x, z);
                    Color color = ColorOf(board, x, z);
                    AddTop(verts, cols, tris, x, z, y, color);
                    Skirt(board, verts, cols, tris, x, z, y, color, x - 1, z);
                    Skirt(board, verts, cols, tris, x, z, y, color, x + 1, z);
                    Skirt(board, verts, cols, tris, x, z, y, color, x, z - 1);
                    Skirt(board, verts, cols, tris, x, z, y, color, x, z + 1);
                }
            }
            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        static void Skirt(GridBoard board, List<Vector3> verts, List<Color> cols, List<int> tris, int x, int z, float y, Color color, int nx, int nz)
        {
            if (!board.InBounds(nx, nz)) return;
            float ny = board.SurfaceY(nx, nz);
            if (ny >= y - 0.02f) return;
            Color shade = color * 0.72f;
            shade.a = 1f;
            if (nx < x) AddWall(verts, cols, tris, new Vector3(x, y, z), new Vector3(x, y, z + 1), ny, shade);
            else if (nx > x) AddWall(verts, cols, tris, new Vector3(x + 1, y, z + 1), new Vector3(x + 1, y, z), ny, shade);
            else if (nz < z) AddWall(verts, cols, tris, new Vector3(x + 1, y, z), new Vector3(x, y, z), ny, shade);
            else AddWall(verts, cols, tris, new Vector3(x, y, z + 1), new Vector3(x + 1, y, z + 1), ny, shade);
        }

        static void AddTop(List<Vector3> v, List<Color> c, List<int> t, int x, int z, float y, Color color)
        {
            int i = v.Count;
            v.Add(new Vector3(x, y, z));
            v.Add(new Vector3(x + 1, y, z));
            v.Add(new Vector3(x, y, z + 1));
            v.Add(new Vector3(x + 1, y, z + 1));
            c.Add(color); c.Add(color); c.Add(color); c.Add(color);
            t.Add(i); t.Add(i + 2); t.Add(i + 1);
            t.Add(i + 2); t.Add(i + 3); t.Add(i + 1);
        }

        static void AddWall(List<Vector3> v, List<Color> c, List<int> t, Vector3 a, Vector3 b, float low, Color color)
        {
            int i = v.Count;
            v.Add(a);
            v.Add(b);
            v.Add(new Vector3(a.x, low, a.z));
            v.Add(new Vector3(b.x, low, b.z));
            c.Add(color); c.Add(color); c.Add(color); c.Add(color);
            t.Add(i); t.Add(i + 2); t.Add(i + 1);
            t.Add(i + 2); t.Add(i + 3); t.Add(i + 1);
        }

        static Color ColorOf(GridBoard board, int x, int z)
        {
            int i = board.Index(x, z);
            byte surface = board.surface[i];
            Color color;
            if (surface == GridBoard.SurfaceWater)
            {
                bool shore = NearDry(board, x, z);
                color = shore ? new Color(0.20f, 0.55f, 0.52f) : new Color(0.08f, 0.32f, 0.40f);
            }
            else if (surface == GridBoard.SurfaceDirt)
                color = ((x + z) & 1) == 0 ? new Color(0.55f, 0.34f, 0.16f) : new Color(0.64f, 0.42f, 0.20f);
            else if (surface == GridBoard.SurfaceDitch)
                color = new Color(0.28f, 0.16f, 0.08f);
            else if (surface == GridBoard.SurfaceCrop)
                color = (z & 1) == 0 ? new Color(0.78f, 0.64f, 0.16f) : new Color(0.62f, 0.58f, 0.16f);
            else
            {
                float t = board.height[i] / (float)GameConfig.MaxHeight;
                color = Color.Lerp(new Color(0.18f, 0.40f, 0.16f), new Color(0.62f, 0.50f, 0.30f), t);
            }
            float n = (CityVisuals.Hash(x, z) % 1000) / 1000f;
            float k = 0.88f + n * 0.24f;
            return new Color(color.r * k, color.g * k, color.b * k, 1f);
        }

        static bool NearDry(GridBoard board, int x, int z)
        {
            if (!board.IsWater(x - 1, z) || !board.IsWater(x + 1, z) || !board.IsWater(x, z - 1) || !board.IsWater(x, z + 1)) return true;
            return false;
        }
    }
}

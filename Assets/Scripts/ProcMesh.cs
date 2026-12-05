using System.Collections.Generic;
using UnityEngine;

namespace Yonkers
{
    public static class ProcMesh
    {
        static Mesh cube;
        static Mesh cylinder;
        static Mesh zombie;
        static Mesh wall;
        static Mesh turret;
        static Mesh rifle;
        static Mesh tank;
        static Mesh support;
        static Material concrete;
        static Material olive;
        static Material oliveDark;
        static Material metal;
        static Material zombieMat;
        static Shader lit;

        public static Shader LitShader()
        {
            if (lit != null) return lit;
            lit = Shader.Find("Standard");
            if (lit == null) lit = Shader.Find("Diffuse");
            if (lit == null) lit = Shader.Find("Sprites/Default");
            return lit;
        }

        public static Material MakeLit(Color color, float metal, float smooth)
        {
            var mat = new Material(LitShader());
            mat.color = color;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metal);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smooth);
            if (mat.HasProperty("_Cull")) mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            mat.enableInstancing = true;
            return mat;
        }

        public static Material Concrete()
        {
            if (concrete == null) concrete = MakeLit(ArtPalette.Concrete, 0.05f, 0.12f);
            return concrete;
        }

        public static Material Olive()
        {
            if (olive == null) olive = MakeLit(ArtPalette.Olive, 0.15f, 0.22f);
            return olive;
        }

        public static Material OliveDark()
        {
            if (oliveDark == null) oliveDark = MakeLit(ArtPalette.OliveDark, 0.2f, 0.28f);
            return oliveDark;
        }

        public static Material Metal()
        {
            if (metal == null) metal = MakeLit(ArtPalette.Metal, 0.45f, 0.35f);
            return metal;
        }

        public static Material ZombieMat()
        {
            if (zombieMat == null)
            {
                zombieMat = MakeLit(Color.white, 0.02f, 0.08f);
                zombieMat.enableInstancing = true;
            }
            return zombieMat;
        }

        public static Mesh CubeMesh()
        {
            if (cube != null) return cube;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube = go.GetComponent<MeshFilter>().sharedMesh;
            Trash(go);
            return cube;
        }

        public static Mesh CylinderMesh()
        {
            if (cylinder != null) return cylinder;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cylinder = go.GetComponent<MeshFilter>().sharedMesh;
            Trash(go);
            return cylinder;
        }

        public static Mesh ZombieMesh()
        {
            if (zombie != null) return zombie;
            var hunch = Quaternion.Euler(22f, 0f, 0f);
            zombie = Combine(
                Part(new Vector3(-0.1f, 0.38f, 0f), new Vector3(0.16f, 0.7f, 0.16f), Quaternion.identity),
                Part(new Vector3(0.1f, 0.38f, 0f), new Vector3(0.16f, 0.7f, 0.16f), Quaternion.identity),
                Part(new Vector3(0f, 0.95f, 0.05f), new Vector3(0.42f, 0.5f, 0.24f), hunch),
                Part(new Vector3(0f, 1.28f, 0.16f), new Vector3(0.24f, 0.24f, 0.24f), hunch),
                Part(new Vector3(-0.26f, 0.95f, 0.22f), new Vector3(0.12f, 0.42f, 0.12f), Quaternion.Euler(70f, 0f, 18f)),
                Part(new Vector3(0.26f, 0.95f, 0.22f), new Vector3(0.12f, 0.42f, 0.12f), Quaternion.Euler(70f, 0f, -18f))
            );
            zombie.name = "Zombie";
            return zombie;
        }

        public static Mesh WallMesh()
        {
            if (wall != null) return wall;
            wall = Combine(
                Part(new Vector3(0f, 0.28f, 0f), new Vector3(0.92f, 0.56f, 0.46f), Quaternion.identity),
                Part(new Vector3(0f, 0.62f, 0f), new Vector3(0.72f, 0.22f, 0.36f), Quaternion.identity)
            );
            wall.name = "Wall";
            return wall;
        }

        public static Mesh TurretMesh()
        {
            if (turret != null) return turret;
            turret = Combine(
                Part(new Vector3(0f, 0.28f, 0f), new Vector3(0.9f, 0.36f, 0.9f), Quaternion.identity),
                Part(new Vector3(0f, 0.62f, 0f), new Vector3(0.42f, 0.36f, 0.42f), Quaternion.identity),
                Part(new Vector3(0f, 0.7f, 0.46f), new Vector3(0.1f, 0.1f, 0.7f), Quaternion.identity)
            );
            turret.name = "Turret";
            return turret;
        }

        public static Mesh RifleMesh()
        {
            if (rifle != null) return rifle;
            rifle = Combine(
                Part(new Vector3(0f, 0.9f, 0f), new Vector3(0.32f, 0.7f, 0.22f), Quaternion.identity),
                Part(new Vector3(0f, 1.38f, 0f), new Vector3(0.22f, 0.22f, 0.22f), Quaternion.identity),
                Part(new Vector3(0.1f, 1.05f, 0.32f), new Vector3(0.06f, 0.06f, 0.55f), Quaternion.identity)
            );
            rifle.name = "Rifle";
            return rifle;
        }

        public static Mesh TankMesh()
        {
            if (tank != null) return tank;
            tank = Combine(
                Part(new Vector3(0f, 0.38f, 0f), new Vector3(1.15f, 0.42f, 1.7f), Quaternion.identity),
                Part(new Vector3(-0.62f, 0.32f, 0f), new Vector3(0.22f, 0.36f, 1.85f), Quaternion.identity),
                Part(new Vector3(0.62f, 0.32f, 0f), new Vector3(0.22f, 0.36f, 1.85f), Quaternion.identity),
                Part(new Vector3(0f, 0.78f, -0.05f), new Vector3(0.62f, 0.36f, 0.7f), Quaternion.identity),
                Part(new Vector3(0f, 0.84f, 0.7f), new Vector3(0.12f, 0.12f, 1.15f), Quaternion.identity)
            );
            tank.name = "Tank";
            return tank;
        }

        public static Mesh SupportMesh()
        {
            if (support != null) return support;
            support = Combine(
                Part(new Vector3(0f, 0.45f, 0f), new Vector3(0.95f, 0.55f, 1.7f), Quaternion.identity),
                Part(new Vector3(0f, 0.85f, -0.35f), new Vector3(0.8f, 0.4f, 0.7f), Quaternion.identity),
                Part(new Vector3(0f, 1.15f, -0.15f), new Vector3(0.04f, 0.55f, 0.04f), Quaternion.identity)
            );
            support.name = "Support";
            return support;
        }

        public static Mesh Building(float w, float h, float d, out Mesh roof)
        {
            var sides = new List<Vector3>();
            var sideUv = new List<Vector2>();
            var sideTri = new List<int>();
            var topV = new List<Vector3>();
            var topUv = new List<Vector2>();
            var topTri = new List<int>();
            float hw = w * 0.5f;
            float hd = d * 0.5f;
            AddFace(sides, sideUv, sideTri, new Vector3(-hw, 0f, hd), new Vector3(w, 0f, 0f), new Vector3(0f, h, 0f));
            AddFace(sides, sideUv, sideTri, new Vector3(hw, 0f, -hd), new Vector3(-w, 0f, 0f), new Vector3(0f, h, 0f));
            AddFace(sides, sideUv, sideTri, new Vector3(hw, 0f, hd), new Vector3(0f, 0f, -d), new Vector3(0f, h, 0f));
            AddFace(sides, sideUv, sideTri, new Vector3(-hw, 0f, -hd), new Vector3(0f, 0f, d), new Vector3(0f, h, 0f));
            AddFace(topV, topUv, topTri, new Vector3(-hw, h, hd), new Vector3(w, 0f, 0f), new Vector3(0f, 0f, -d));
            var mesh = new Mesh();
            mesh.name = "Building";
            mesh.subMeshCount = 2;
            var verts = new List<Vector3>(sides);
            verts.AddRange(topV);
            var uvs = new List<Vector2>(sideUv);
            uvs.AddRange(topUv);
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(sideTri, 0);
            for (int i = 0; i < topTri.Count; i++) topTri[i] += sides.Count;
            mesh.SetTriangles(topTri, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            roof = null;
            return mesh;
        }

        public static GameObject Visual(Mesh mesh, Material mat, Transform parent, Vector3 localPos, float scale)
        {
            var go = new GameObject(mesh != null ? mesh.name : "Visual");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = Vector3.one * scale;
            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return go;
        }

        static CombineInstance Part(Vector3 pos, Vector3 scale, Quaternion rot)
        {
            return new CombineInstance
            {
                mesh = CubeMesh(),
                transform = Matrix4x4.TRS(pos, rot, scale)
            };
        }

        static Mesh Combine(params CombineInstance[] parts)
        {
            var mesh = new Mesh();
            mesh.CombineMeshes(parts, true, true);
            mesh.RecalculateBounds();
            return mesh;
        }

        static void AddFace(List<Vector3> v, List<Vector2> uv, List<int> t, Vector3 origin, Vector3 right, Vector3 up)
        {
            int i = v.Count;
            v.Add(origin);
            v.Add(origin + right);
            v.Add(origin + up);
            v.Add(origin + right + up);
            float ru = right.magnitude;
            float uu = up.magnitude;
            uv.Add(new Vector2(0f, 0f));
            uv.Add(new Vector2(ru, 0f));
            uv.Add(new Vector2(0f, uu));
            uv.Add(new Vector2(ru, uu));
            t.Add(i);
            t.Add(i + 2);
            t.Add(i + 1);
            t.Add(i + 2);
            t.Add(i + 3);
            t.Add(i + 1);
        }

        static void Trash(GameObject go)
        {
            if (Application.isPlaying) Object.Destroy(go);
            else Object.DestroyImmediate(go);
        }
    }
}

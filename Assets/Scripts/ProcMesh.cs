using System.Collections.Generic;
using UnityEngine;

namespace Yonkers
{
    public static class ProcMesh
    {
        static Mesh cube;
        static Mesh cylinder;
        static Mesh zombie;
        static Mesh zombieB;
        static Mesh runner;
        static Mesh brute;
        static Mesh wall;
        static Mesh turret;
        static Mesh cannon;
        static Mesh rifle;
        static Mesh rifleB;
        static Mesh tank;
        static Mesh tankB;
        static Mesh support;
        static Mesh scout;
        static Mesh gunship;
        static Mesh fighter;
        static Mesh scoutGear;
        static Mesh gunshipGear;
        static Mesh fighterGear;
        static Mesh bomber;
        static Mesh bomberGear;
        static Mesh mortar;
        static Mesh engineer;
        static Mesh artillery;
        static Mesh barracks;
        static Mesh airport;
        static Mesh plant;
        static Mesh tree;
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
                Part(new Vector3(0f, 0.95f, 0.05f), new Vector3(0.46f, 0.52f, 0.26f), hunch),
                Part(new Vector3(0f, 1.28f, 0.16f), new Vector3(0.26f, 0.24f, 0.24f), hunch),
                Part(new Vector3(-0.28f, 1.05f, 0.02f), new Vector3(0.16f, 0.12f, 0.16f), Quaternion.identity),
                Part(new Vector3(0.28f, 1.05f, 0.02f), new Vector3(0.16f, 0.12f, 0.16f), Quaternion.identity),
                Part(new Vector3(-0.26f, 0.95f, 0.22f), new Vector3(0.12f, 0.42f, 0.12f), Quaternion.Euler(70f, 0f, 18f)),
                Part(new Vector3(0.26f, 0.95f, 0.22f), new Vector3(0.12f, 0.42f, 0.12f), Quaternion.Euler(70f, 0f, -18f))
            );
            zombie.name = "Zombie";
            return zombie;
        }

        public static Mesh ZombieMeshB()
        {
            if (zombieB != null) return zombieB;
            zombieB = Combine(
                Part(new Vector3(-0.12f, 0.42f, 0f), new Vector3(0.14f, 0.78f, 0.14f), Quaternion.identity),
                Part(new Vector3(0.12f, 0.36f, 0.04f), new Vector3(0.14f, 0.62f, 0.14f), Quaternion.Euler(0f, 0f, 8f)),
                Part(new Vector3(0f, 1.02f, 0.02f), new Vector3(0.38f, 0.55f, 0.22f), Quaternion.Euler(8f, 0f, 0f)),
                Part(new Vector3(0.04f, 1.4f, 0.08f), new Vector3(0.22f, 0.22f, 0.22f), Quaternion.identity),
                Part(new Vector3(-0.28f, 0.9f, 0.28f), new Vector3(0.1f, 0.48f, 0.1f), Quaternion.Euler(80f, 10f, 24f)),
                Part(new Vector3(0.24f, 0.85f, 0.05f), new Vector3(0.1f, 0.5f, 0.1f), Quaternion.Euler(20f, 0f, -30f))
            );
            zombieB.name = "ZombieB";
            return zombieB;
        }

        public static Mesh RunnerMesh()
        {
            if (runner != null) return runner;
            var lean = Quaternion.Euler(28f, 0f, 0f);
            runner = Combine(
                Part(new Vector3(-0.08f, 0.42f, 0.08f), new Vector3(0.12f, 0.78f, 0.12f), Quaternion.Euler(-18f, 0f, 0f)),
                Part(new Vector3(0.08f, 0.42f, -0.02f), new Vector3(0.12f, 0.78f, 0.12f), Quaternion.Euler(16f, 0f, 0f)),
                Part(new Vector3(0f, 1.05f, 0.16f), new Vector3(0.28f, 0.48f, 0.18f), lean),
                Part(new Vector3(0f, 1.38f, 0.32f), new Vector3(0.18f, 0.18f, 0.2f), lean),
                Part(new Vector3(-0.2f, 1.0f, 0.34f), new Vector3(0.08f, 0.4f, 0.08f), Quaternion.Euler(60f, 0f, 20f)),
                Part(new Vector3(0.2f, 1.0f, 0.34f), new Vector3(0.08f, 0.4f, 0.08f), Quaternion.Euler(60f, 0f, -20f))
            );
            runner.name = "Runner";
            return runner;
        }

        public static Mesh BruteMesh()
        {
            if (brute != null) return brute;
            brute = Combine(
                Part(new Vector3(-0.16f, 0.4f, 0f), new Vector3(0.22f, 0.72f, 0.22f), Quaternion.identity),
                Part(new Vector3(0.16f, 0.4f, 0f), new Vector3(0.22f, 0.72f, 0.22f), Quaternion.identity),
                Part(new Vector3(0f, 1.05f, 0.04f), new Vector3(0.7f, 0.62f, 0.36f), Quaternion.identity),
                Part(new Vector3(0f, 1.5f, 0.08f), new Vector3(0.32f, 0.28f, 0.3f), Quaternion.identity),
                Part(new Vector3(-0.42f, 1.0f, 0.16f), new Vector3(0.18f, 0.55f, 0.18f), Quaternion.Euler(30f, 0f, 16f)),
                Part(new Vector3(0.42f, 1.0f, 0.16f), new Vector3(0.18f, 0.55f, 0.18f), Quaternion.Euler(30f, 0f, -16f))
            );
            brute.name = "Brute";
            return brute;
        }

        public static Mesh WallMesh()
        {
            if (wall != null) return wall;
            wall = Combine(
                Part(new Vector3(0f, 0.28f, 0f), new Vector3(1.04f, 0.52f, 0.78f), Quaternion.identity),
                Part(new Vector3(0f, 0.66f, 0f), new Vector3(1.04f, 0.22f, 0.62f), Quaternion.identity),
                Part(new Vector3(0f, 0.86f, 0.04f), new Vector3(1.02f, 0.16f, 0.28f), Quaternion.identity),
                Part(new Vector3(0f, 0.42f, 0.36f), new Vector3(0.92f, 0.22f, 0.12f), Quaternion.identity)
            );
            wall.name = "Wall";
            return wall;
        }

        public static Mesh TurretMesh()
        {
            if (turret != null) return turret;
            turret = Combine(
                Part(new Vector3(0f, 0.14f, 0f), new Vector3(1.15f, 0.24f, 1.15f), Quaternion.identity),
                Part(new Vector3(-0.46f, 0.4f, -0.28f), new Vector3(0.28f, 0.32f, 0.4f), Quaternion.identity),
                Part(new Vector3(0.46f, 0.4f, -0.28f), new Vector3(0.28f, 0.32f, 0.4f), Quaternion.identity),
                Part(new Vector3(0f, 0.62f, -0.05f), new Vector3(0.52f, 0.42f, 0.52f), Quaternion.identity),
                Part(new Vector3(0f, 0.72f, 0.28f), new Vector3(0.22f, 0.16f, 0.22f), Quaternion.identity),
                Part(new Vector3(0f, 0.72f, 0.72f), new Vector3(0.1f, 0.1f, 0.95f), Quaternion.identity),
                Part(new Vector3(0.16f, 0.95f, -0.05f), new Vector3(0.05f, 0.28f, 0.05f), Quaternion.identity)
            );
            turret.name = "Turret";
            return turret;
        }

        public static Mesh CannonMesh()
        {
            if (cannon != null) return cannon;
            cannon = Combine(
                Part(new Vector3(0f, 0.2f, 0f), new Vector3(1.15f, 0.28f, 1.25f), Quaternion.identity),
                Part(new Vector3(-0.48f, 0.34f, 0f), new Vector3(0.18f, 0.32f, 1.2f), Quaternion.identity),
                Part(new Vector3(0.48f, 0.34f, 0f), new Vector3(0.18f, 0.32f, 1.2f), Quaternion.identity),
                Part(new Vector3(0f, 0.62f, -0.12f), new Vector3(0.62f, 0.42f, 0.78f), Quaternion.identity),
                Part(new Vector3(0f, 0.78f, 0.18f), new Vector3(0.5f, 0.36f, 0.08f), Quaternion.identity),
                Part(new Vector3(0f, 0.74f, 0.85f), new Vector3(0.18f, 0.18f, 1.45f), Quaternion.identity),
                Part(new Vector3(0f, 0.95f, -0.15f), new Vector3(0.08f, 0.28f, 0.08f), Quaternion.identity)
            );
            cannon.name = "Cannon";
            return cannon;
        }

        public static Mesh RifleMesh()
        {
            if (rifle != null) return rifle;
            rifle = Combine(
                Part(new Vector3(-0.08f, 0.38f, 0f), new Vector3(0.1f, 0.7f, 0.1f), Quaternion.identity),
                Part(new Vector3(0.08f, 0.38f, 0f), new Vector3(0.1f, 0.7f, 0.1f), Quaternion.identity),
                Part(new Vector3(0f, 0.95f, 0f), new Vector3(0.34f, 0.48f, 0.22f), Quaternion.identity),
                Part(new Vector3(0f, 1.38f, 0f), new Vector3(0.2f, 0.2f, 0.2f), Quaternion.identity),
                Part(new Vector3(0.12f, 1.02f, 0.34f), new Vector3(0.05f, 0.05f, 0.62f), Quaternion.identity)
            );
            rifle.name = "Rifle";
            return rifle;
        }

        public static Mesh RifleMeshB()
        {
            if (rifleB != null) return rifleB;
            rifleB = Combine(
                Part(new Vector3(0f, 0.88f, 0f), new Vector3(0.36f, 0.62f, 0.24f), Quaternion.identity),
                Part(new Vector3(0f, 1.32f, 0.02f), new Vector3(0.24f, 0.2f, 0.24f), Quaternion.identity),
                Part(new Vector3(0f, 1.48f, 0.02f), new Vector3(0.28f, 0.08f, 0.28f), Quaternion.identity),
                Part(new Vector3(0.16f, 1.02f, 0.28f), new Vector3(0.05f, 0.05f, 0.62f), Quaternion.identity),
                Part(new Vector3(0f, 1.05f, -0.16f), new Vector3(0.22f, 0.28f, 0.12f), Quaternion.identity)
            );
            rifleB.name = "RifleB";
            return rifleB;
        }

        public static Mesh TankMesh()
        {
            if (tank != null) return tank;
            tank = Combine(
                Part(new Vector3(0f, 0.38f, 0f), new Vector3(1.15f, 0.42f, 1.7f), Quaternion.identity),
                Part(new Vector3(-0.62f, 0.32f, 0f), new Vector3(0.22f, 0.36f, 1.85f), Quaternion.identity),
                Part(new Vector3(0.62f, 0.32f, 0f), new Vector3(0.22f, 0.36f, 1.85f), Quaternion.identity),
                Part(new Vector3(0f, 0.78f, -0.05f), new Vector3(0.62f, 0.36f, 0.7f), Quaternion.identity),
                Part(new Vector3(0f, 1.02f, -0.05f), new Vector3(0.28f, 0.16f, 0.28f), Quaternion.identity),
                Part(new Vector3(0f, 0.84f, 0.7f), new Vector3(0.12f, 0.12f, 1.15f), Quaternion.identity)
            );
            tank.name = "Tank";
            return tank;
        }

        public static Mesh TankMeshB()
        {
            if (tankB != null) return tankB;
            tankB = Combine(
                Part(new Vector3(0f, 0.36f, 0f), new Vector3(1.25f, 0.38f, 1.55f), Quaternion.identity),
                Part(new Vector3(-0.7f, 0.3f, 0f), new Vector3(0.2f, 0.34f, 1.7f), Quaternion.identity),
                Part(new Vector3(0.7f, 0.3f, 0f), new Vector3(0.2f, 0.34f, 1.7f), Quaternion.identity),
                Part(new Vector3(0f, 0.72f, -0.1f), new Vector3(0.7f, 0.32f, 0.85f), Quaternion.identity),
                Part(new Vector3(0.12f, 0.78f, 0.55f), new Vector3(0.1f, 0.1f, 0.85f), Quaternion.identity),
                Part(new Vector3(0f, 0.48f, 0.85f), new Vector3(1.05f, 0.28f, 0.12f), Quaternion.identity)
            );
            tankB.name = "TankB";
            return tankB;
        }

        public static Mesh ScoutMesh()
        {
            if (scout != null) return scout;
            scout = Combine(
                Part(new Vector3(0f, 0.42f, 0.05f), new Vector3(0.22f, 0.16f, 2.55f), Quaternion.identity),
                Part(new Vector3(0f, 0.4f, 1.4f), new Vector3(0.12f, 0.1f, 0.42f), Quaternion.identity),
                Part(new Vector3(0f, 0.56f, 0.28f), new Vector3(0.2f, 0.12f, 0.46f), Quaternion.identity),
                Part(new Vector3(0f, 0.58f, 0.18f), new Vector3(4.35f, 0.04f, 0.38f), Quaternion.identity),
                Part(new Vector3(0f, 0.78f, -1.08f), new Vector3(0.045f, 0.46f, 0.22f), Quaternion.identity),
                Part(new Vector3(0f, 0.52f, -1.16f), new Vector3(1.05f, 0.035f, 0.18f), Quaternion.identity)
            );
            scout.name = "Scout";
            return scout;
        }

        public static Mesh ScoutGearMesh()
        {
            if (scoutGear != null) return scoutGear;
            scoutGear = Combine(
                Part(new Vector3(0f, 0.24f, 0.35f), new Vector3(0.14f, 0.12f, 0.16f), Quaternion.identity),
                Part(new Vector3(-1.15f, 0.5f, 0.28f), new Vector3(0.05f, 0.05f, 0.42f), Quaternion.identity),
                Part(new Vector3(1.15f, 0.5f, 0.28f), new Vector3(0.05f, 0.05f, 0.42f), Quaternion.identity)
            );
            scoutGear.name = "ScoutGear";
            return scoutGear;
        }

        public static Mesh GunshipMesh()
        {
            if (gunship != null) return gunship;
            gunship = Combine(
                Part(new Vector3(0f, 0.5f, 0.02f), new Vector3(0.82f, 0.4f, 2.45f), Quaternion.identity),
                Part(new Vector3(0f, 0.44f, 1.32f), new Vector3(0.5f, 0.28f, 0.7f), Quaternion.identity),
                Part(new Vector3(0f, 0.78f, 0.42f), new Vector3(0.38f, 0.2f, 0.55f), Quaternion.identity),
                Part(new Vector3(0f, 0.7f, -0.02f), new Vector3(4.9f, 0.1f, 0.82f), Quaternion.identity),
                Part(new Vector3(-2.4f, 0.7f, 0.02f), new Vector3(0.14f, 0.26f, 0.58f), Quaternion.identity),
                Part(new Vector3(2.4f, 0.7f, 0.02f), new Vector3(0.14f, 0.26f, 0.58f), Quaternion.identity),
                Part(new Vector3(-1.05f, 0.38f, 0.08f), new Vector3(0.46f, 0.34f, 1.4f), Quaternion.identity),
                Part(new Vector3(1.05f, 0.38f, 0.08f), new Vector3(0.46f, 0.34f, 1.4f), Quaternion.identity),
                Part(new Vector3(-1.05f, 0.38f, 0.78f), new Vector3(0.52f, 0.38f, 0.14f), Quaternion.identity),
                Part(new Vector3(1.05f, 0.38f, 0.78f), new Vector3(0.52f, 0.38f, 0.14f), Quaternion.identity),
                Part(new Vector3(-0.32f, 1.02f, -1.08f), new Vector3(0.08f, 0.64f, 0.34f), Quaternion.identity),
                Part(new Vector3(0.32f, 1.02f, -1.08f), new Vector3(0.08f, 0.64f, 0.34f), Quaternion.identity),
                Part(new Vector3(0f, 0.82f, -1.18f), new Vector3(1.4f, 0.06f, 0.28f), Quaternion.identity)
            );
            gunship.name = "Gunship";
            return gunship;
        }

        public static Mesh GunshipGearMesh()
        {
            if (gunshipGear != null) return gunshipGear;
            gunshipGear = Combine(
                Part(new Vector3(0f, 0.24f, 1.45f), new Vector3(0.16f, 0.16f, 1.15f), Quaternion.identity),
                Part(new Vector3(0f, 0.24f, 2.05f), new Vector3(0.24f, 0.24f, 0.14f), Quaternion.identity),
                Part(new Vector3(-1.75f, 0.5f, 0.05f), new Vector3(0.1f, 0.28f, 0.14f), Quaternion.identity),
                Part(new Vector3(1.75f, 0.5f, 0.05f), new Vector3(0.1f, 0.28f, 0.14f), Quaternion.identity),
                Part(new Vector3(-1.75f, 0.3f, 0.22f), new Vector3(0.14f, 0.14f, 0.95f), Quaternion.identity),
                Part(new Vector3(1.75f, 0.3f, 0.22f), new Vector3(0.14f, 0.14f, 0.95f), Quaternion.identity),
                Part(new Vector3(-0.55f, 0.22f, 0.2f), new Vector3(0.18f, 0.18f, 0.62f), Quaternion.identity),
                Part(new Vector3(0.55f, 0.22f, 0.2f), new Vector3(0.18f, 0.18f, 0.62f), Quaternion.identity)
            );
            gunshipGear.name = "GunshipGear";
            return gunshipGear;
        }

        public static Mesh FighterMesh()
        {
            if (fighter != null) return fighter;
            fighter = Combine(
                Part(new Vector3(0f, 0.4f, 0.02f), new Vector3(0.28f, 0.18f, 2.15f), Quaternion.identity),
                Part(new Vector3(0f, 0.38f, 1.18f), new Vector3(0.14f, 0.12f, 0.48f), Quaternion.identity),
                Part(new Vector3(0f, 0.54f, 0.18f), new Vector3(0.18f, 0.1f, 0.38f), Quaternion.identity),
                Part(new Vector3(-0.95f, 0.38f, -0.12f), new Vector3(1.65f, 0.045f, 0.36f), Quaternion.Euler(0f, 26f, 0f)),
                Part(new Vector3(0.95f, 0.38f, -0.12f), new Vector3(1.65f, 0.045f, 0.36f), Quaternion.Euler(0f, -26f, 0f)),
                Part(new Vector3(0f, 0.68f, -0.82f), new Vector3(0.05f, 0.46f, 0.3f), Quaternion.identity),
                Part(new Vector3(-0.28f, 0.46f, -0.95f), new Vector3(0.55f, 0.035f, 0.16f), Quaternion.Euler(0f, 16f, 0f)),
                Part(new Vector3(0.28f, 0.46f, -0.95f), new Vector3(0.55f, 0.035f, 0.16f), Quaternion.Euler(0f, -16f, 0f))
            );
            fighter.name = "Fighter";
            return fighter;
        }

        public static Mesh FighterGearMesh()
        {
            if (fighterGear != null) return fighterGear;
            fighterGear = Combine(
                Part(new Vector3(0f, 0.28f, 1.05f), new Vector3(0.06f, 0.06f, 0.7f), Quaternion.identity),
                Part(new Vector3(-0.85f, 0.26f, 0.05f), new Vector3(0.1f, 0.1f, 0.62f), Quaternion.identity),
                Part(new Vector3(0.85f, 0.26f, 0.05f), new Vector3(0.1f, 0.1f, 0.62f), Quaternion.identity)
            );
            fighterGear.name = "FighterGear";
            return fighterGear;
        }

        public static Mesh BomberMesh()
        {
            if (bomber != null) return bomber;
            bomber = Combine(
                Part(new Vector3(0f, 0.36f, 0.05f), new Vector3(0.42f, 0.16f, 2.05f), Quaternion.identity),
                Part(new Vector3(0f, 0.34f, 1.15f), new Vector3(0.18f, 0.1f, 0.4f), Quaternion.identity),
                Part(new Vector3(0f, 0.5f, 0.2f), new Vector3(0.22f, 0.1f, 0.36f), Quaternion.identity),
                Part(new Vector3(0f, 0.42f, -0.05f), new Vector3(3.1f, 0.05f, 0.55f), Quaternion.identity),
                Part(new Vector3(-0.7f, 0.28f, 0.05f), new Vector3(0.28f, 0.16f, 0.7f), Quaternion.identity),
                Part(new Vector3(0.7f, 0.28f, 0.05f), new Vector3(0.28f, 0.16f, 0.7f), Quaternion.identity),
                Part(new Vector3(0f, 0.58f, -0.85f), new Vector3(0.05f, 0.32f, 0.22f), Quaternion.identity)
            );
            bomber.name = "Bomber";
            return bomber;
        }

        public static Mesh BomberGearMesh()
        {
            if (bomberGear != null) return bomberGear;
            bomberGear = Combine(
                Part(new Vector3(-0.85f, 0.22f, 0.1f), new Vector3(0.12f, 0.1f, 0.45f), Quaternion.identity),
                Part(new Vector3(0.85f, 0.22f, 0.1f), new Vector3(0.12f, 0.1f, 0.45f), Quaternion.identity),
                Part(new Vector3(0f, 0.2f, 0.15f), new Vector3(0.16f, 0.12f, 0.4f), Quaternion.identity)
            );
            bomberGear.name = "BomberGear";
            return bomberGear;
        }

        public static Mesh MortarMesh()
        {
            if (mortar != null) return mortar;
            mortar = Combine(
                Part(new Vector3(0f, 0.28f, 0f), new Vector3(0.7f, 0.22f, 1.05f), Quaternion.identity),
                Part(new Vector3(-0.38f, 0.22f, 0f), new Vector3(0.12f, 0.2f, 1.1f), Quaternion.identity),
                Part(new Vector3(0.38f, 0.22f, 0f), new Vector3(0.12f, 0.2f, 1.1f), Quaternion.identity),
                Part(new Vector3(0f, 0.55f, 0.15f), new Vector3(0.12f, 0.12f, 0.95f), Quaternion.Euler(-28f, 0f, 0f)),
                Part(new Vector3(0f, 0.72f, -0.35f), new Vector3(0.28f, 0.16f, 0.28f), Quaternion.identity)
            );
            mortar.name = "Mortar";
            return mortar;
        }

        public static Mesh EngineerMesh()
        {
            if (engineer != null) return engineer;
            engineer = Combine(
                Part(new Vector3(0f, 0.55f, 0f), new Vector3(0.32f, 0.55f, 0.22f), Quaternion.identity),
                Part(new Vector3(0f, 0.95f, 0.02f), new Vector3(0.22f, 0.22f, 0.2f), Quaternion.identity),
                Part(new Vector3(0f, 0.62f, -0.12f), new Vector3(0.28f, 0.32f, 0.16f), Quaternion.identity),
                Part(new Vector3(0.16f, 0.7f, 0.18f), new Vector3(0.08f, 0.08f, 0.45f), Quaternion.Euler(20f, 0f, 0f)),
                Part(new Vector3(-0.12f, 0.35f, 0.02f), new Vector3(0.1f, 0.32f, 0.1f), Quaternion.identity),
                Part(new Vector3(0.12f, 0.35f, 0.02f), new Vector3(0.1f, 0.32f, 0.1f), Quaternion.identity)
            );
            engineer.name = "Engineer";
            return engineer;
        }

        public static Mesh ArtilleryMesh()
        {
            if (artillery != null) return artillery;
            artillery = Combine(
                Part(new Vector3(0f, 0.32f, 0f), new Vector3(0.85f, 0.32f, 1.25f), Quaternion.identity),
                Part(new Vector3(-0.5f, 0.26f, 0f), new Vector3(0.16f, 0.28f, 1.35f), Quaternion.identity),
                Part(new Vector3(0.5f, 0.26f, 0f), new Vector3(0.16f, 0.28f, 1.35f), Quaternion.identity),
                Part(new Vector3(0f, 0.58f, -0.18f), new Vector3(0.48f, 0.26f, 0.48f), Quaternion.identity),
                Part(new Vector3(0f, 0.78f, 0.55f), new Vector3(0.1f, 0.1f, 1.55f), Quaternion.Euler(-18f, 0f, 0f))
            );
            artillery.name = "Artillery";
            return artillery;
        }

        public static Mesh BarracksMesh()
        {
            if (barracks != null) return barracks;
            barracks = Combine(
                Part(new Vector3(0f, 0.5f, 0f), new Vector3(1.7f, 0.85f, 1.2f), Quaternion.identity),
                Part(new Vector3(0f, 1.05f, 0f), new Vector3(1.9f, 0.18f, 1.4f), Quaternion.identity),
                Part(new Vector3(0.55f, 1.35f, -0.3f), new Vector3(0.28f, 0.55f, 0.28f), Quaternion.identity),
                Part(new Vector3(0f, 0.4f, 0.62f), new Vector3(0.42f, 0.55f, 0.08f), Quaternion.identity),
                Part(new Vector3(-0.7f, 0.55f, 0.62f), new Vector3(0.08f, 0.7f, 0.08f), Quaternion.identity),
                Part(new Vector3(0.7f, 0.55f, 0.62f), new Vector3(0.08f, 0.7f, 0.08f), Quaternion.identity)
            );
            barracks.name = "Barracks";
            return barracks;
        }

        public static Mesh AirportMesh()
        {
            if (airport != null) return airport;
            airport = Combine(
                Part(new Vector3(0f, 0.08f, 0f), new Vector3(1.9f, 0.12f, 1.9f), Quaternion.identity),
                Part(new Vector3(-0.62f, 0.85f, -0.55f), new Vector3(0.28f, 1.45f, 0.28f), Quaternion.identity),
                Part(new Vector3(-0.62f, 1.65f, -0.55f), new Vector3(0.55f, 0.14f, 0.55f), Quaternion.identity),
                Part(new Vector3(0.2f, 0.18f, 0.15f), new Vector3(1.15f, 0.05f, 0.18f), Quaternion.identity),
                Part(new Vector3(-0.15f, 0.18f, -0.2f), new Vector3(0.18f, 0.05f, 1.15f), Quaternion.identity),
                Part(new Vector3(0.55f, 0.55f, 0.55f), new Vector3(0.06f, 0.7f, 0.06f), Quaternion.identity)
            );
            airport.name = "Airport";
            return airport;
        }

        public static Mesh PlantMesh()
        {
            if (plant != null) return plant;
            plant = Combine(
                Part(new Vector3(0f, 0.55f, 0f), new Vector3(1.55f, 0.95f, 1.3f), Quaternion.identity),
                Part(new Vector3(0.48f, 1.4f, -0.28f), new Vector3(0.26f, 1.35f, 0.26f), Quaternion.identity),
                Part(new Vector3(-0.35f, 1.15f, -0.35f), new Vector3(0.18f, 0.7f, 0.18f), Quaternion.identity),
                Part(new Vector3(0f, 1.15f, 0.15f), new Vector3(1.15f, 0.1f, 0.1f), Quaternion.identity),
                Part(new Vector3(-0.45f, 0.55f, 0.68f), new Vector3(0.6f, 0.45f, 0.08f), Quaternion.identity)
            );
            plant.name = "Plant";
            return plant;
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

        public struct Stamp
        {
            public Vector3 pos;
            public Vector3 scale;
            public Quaternion rot;
        }

        public static Mesh Bake(System.Collections.Generic.List<Stamp> stamps)
        {
            if (stamps == null || stamps.Count == 0) return CubeMesh();
            var parts = new CombineInstance[stamps.Count];
            for (int i = 0; i < stamps.Count; i++)
            {
                Stamp s = stamps[i];
                parts[i] = Part(s.pos, s.scale, s.rot);
            }
            var mesh = Combine(parts);
            mesh.name = "Baked";
            return mesh;
        }

        public static Mesh TreeMesh()
        {
            if (tree != null) return tree;
            tree = Combine(
                Part(new Vector3(0f, 0.7f, 0f), new Vector3(0.22f, 1.4f, 0.22f), Quaternion.identity),
                Part(new Vector3(0f, 1.7f, 0f), new Vector3(1.15f, 0.7f, 1.15f), Quaternion.identity),
                Part(new Vector3(0.15f, 2.15f, -0.1f), new Vector3(0.75f, 0.55f, 0.75f), Quaternion.identity),
                Part(new Vector3(-0.2f, 1.95f, 0.15f), new Vector3(0.55f, 0.4f, 0.55f), Quaternion.identity)
            );
            tree.name = "Tree";
            return tree;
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

using System.IO;
using UnityEditor;
using UnityEngine;

namespace Yonkers.EditorTools
{
    public static class PreviewShot
    {
        public static void Take()
        {
            var board = new GridBoard();
            board.Init();
            var root = new GameObject("preview");
            root.hideFlags = HideFlags.HideAndDontSave;
            var city = root.AddComponent<CityVisuals>();
            city.Build(board);

            var camGo = new GameObject("preview-cam");
            camGo.hideFlags = HideFlags.HideAndDontSave;
            var cam = camGo.AddComponent<Camera>();
            CityVisuals.ApplyAtmosphere(cam);
            cam.fieldOfView = 32f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 140f;
            Vector3 focus = new Vector3(18f, 0f, 22f);
            Quaternion rot = Quaternion.Euler(36f, 45f, 0f);
            camGo.transform.rotation = rot;
            camGo.transform.position = focus - rot * Vector3.forward * 48f;

            var sun = Object.FindObjectOfType<Light>();
            if (sun != null) sun.hideFlags = HideFlags.HideAndDontSave;

            for (int i = 0; i < 36; i++)
            {
                var zed = ProcMesh.Visual(ProcMesh.ZombieMesh(), ProcMesh.ZombieMat(), root.transform, Vector3.zero, Random.Range(0.9f, 1.1f));
                zed.hideFlags = HideFlags.HideAndDontSave;
                float x = 13f + (i % 12) * 0.7f;
                float z = 24f + (i / 12) * 1.1f;
                zed.transform.position = new Vector3(x, 0f, z);
                zed.transform.rotation = Quaternion.Euler(0f, 200f, 0f);
                var block = new MaterialPropertyBlock();
                block.SetColor("_Color", Color.Lerp(ArtPalette.Zombie, ArtPalette.ZombieDark, (i % 5) / 5f));
                zed.GetComponent<Renderer>().SetPropertyBlock(block);
            }

            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            Directory.CreateDirectory("Logs");
            File.WriteAllBytes("Logs/preview.png", tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            EditorApplication.Exit(0);
        }
    }
}

using UnityEngine;

namespace Yonkers
{
    // A tree that can catch fire. Spread is driven by CityVisuals so one list
    // ticks every flame and a hard cap keeps a burn from walking the map.
    public class Burnable : MonoBehaviour
    {
        public int cellX;
        public int cellZ;
        public float hp = 48f;
        public bool burning;
        public bool dead;
        public int hops = 2;
        public float spreadIn = 0.85f;
        public Vector3 origin;
        Transform flame;
        Transform core;
        Transform tongue;
        Transform smoke;
        Light glow;
        float puff = 0.35f;
        Renderer[] paint;
        MaterialPropertyBlock tint;

        public void Setup(int x, int z)
        {
            cellX = x;
            cellZ = z;
            paint = GetComponentsInChildren<Renderer>();
        }

        public void Ignite(int hop, Vector3 spark)
        {
            if (burning || dead) return;
            burning = true;
            hops = hop;
            origin = spark;
            hp = 48f;
            spreadIn = 0.85f;
            EnsureFlame();
        }

        public void Hide()
        {
            var rends = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
                if (rends[i] != null) rends[i].enabled = false;
            if (glow != null) glow.enabled = false;
        }

        public void Tick(float dt)
        {
            if (!burning || dead || flame == null) return;
            float pulse = 0.82f + Mathf.Abs(Mathf.Sin(Time.time * 9f + cellX)) * 0.35f;
            flame.localScale = new Vector3(0.62f * pulse, 2.4f * pulse, 0.62f * pulse);
            flame.localPosition = new Vector3(0f, 2.7f + Mathf.Sin(Time.time * 7f) * 0.12f, 0f);
            if (core != null)
            {
                float hot = 0.75f + Mathf.Abs(Mathf.Sin(Time.time * 14f)) * 0.4f;
                core.localScale = new Vector3(0.28f * hot, 1.5f * hot, 0.28f * hot);
                core.localPosition = new Vector3(0.1f, 3.6f + Mathf.Sin(Time.time * 11f) * 0.1f, -0.06f);
            }
            if (tongue != null)
            {
                float flick = 0.7f + Mathf.Abs(Mathf.Sin(Time.time * 12f + cellZ)) * 0.45f;
                tongue.localScale = new Vector3(0.34f * flick, 1.7f * flick, 0.34f * flick);
            }
            if (smoke != null)
            {
                float rise = 0.5f + Mathf.Abs(Mathf.Sin(Time.time * 2.2f + cellX)) * 0.8f;
                smoke.localPosition = new Vector3(0.05f, 5.3f + rise, 0.02f);
                smoke.localScale = new Vector3(1.2f + rise * 0.4f, 1.05f, 1.2f + rise * 0.4f);
            }
            if (glow != null) glow.intensity = 2.6f + Mathf.Sin(Time.time * 11f) * 0.7f;
            puff -= dt;
            if (puff <= 0f)
            {
                puff = 0.7f;
                if (GameRoot.I != null && GameRoot.I.fx != null)
                    GameRoot.I.fx.Puff(transform.position + Vector3.up * 4.2f, new Color(0.22f, 0.2f, 0.18f, 0.7f));
            }
            if (paint != null)
            {
                float charred = 1f - Mathf.Clamp01(hp / 48f);
                if (charred < 0.2f) return;
                Color burned = Color.Lerp(new Color(0.36f, 0.24f, 0.12f), new Color(0.05f, 0.025f, 0.015f), charred);
                if (tint == null) tint = new MaterialPropertyBlock();
                for (int i = 0; i < paint.Length; i++)
                {
                    if (paint[i] == null || paint[i].transform == flame || paint[i].transform == core || paint[i].transform == tongue || paint[i].transform == smoke) continue;
                    paint[i].GetPropertyBlock(tint);
                    tint.SetColor("_Color", burned);
                    paint[i].SetPropertyBlock(tint);
                }
            }
        }

        void EnsureFlame()
        {
            if (flame != null) return;
            Material fire = FireMat();
            Material hot = HotMat();
            Material ash = SmokeMat();
            flame = Column(fire, new Vector3(0f, 2.7f, 0f), new Vector3(0.62f, 2.4f, 0.62f));
            core = Column(hot, new Vector3(0.1f, 3.6f, -0.06f), new Vector3(0.28f, 1.5f, 0.28f));
            tongue = Column(fire, new Vector3(-0.2f, 3.05f, 0.14f), new Vector3(0.34f, 1.7f, 0.34f));
            smoke = Column(ash, new Vector3(0.05f, 5.4f, 0.02f), new Vector3(1.35f, 1.05f, 1.35f));
            var lightGo = new GameObject("FireLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 3.1f, 0f);
            glow = lightGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.55f, 0.16f);
            glow.range = 8f;
            glow.intensity = 3.2f;
            glow.shadows = LightShadows.None;
            for (int i = 0; i < transform.childCount; i++)
            {
                var rend = transform.GetChild(i).GetComponent<Renderer>();
                if (rend != null) rend.enabled = true;
            }
        }

        Transform Column(Material mat, Vector3 localPos, Vector3 scale)
        {
            var body = ProcMesh.Visual(ProcMesh.CubeMesh(), mat, transform, localPos, 1f);
            body.transform.localScale = scale;
            return body.transform;
        }

        static Material fireMat;
        static Material hotMat;
        static Material smokeMat;

        static Material FireMat()
        {
            if (fireMat != null) return fireMat;
            fireMat = ProcMesh.MakeLit(new Color(1f, 0.38f, 0.06f), 0.05f, 0.45f);
            if (fireMat.HasProperty("_EmissionColor"))
            {
                fireMat.EnableKeyword("_EMISSION");
                fireMat.SetColor("_EmissionColor", new Color(1f, 0.32f, 0.04f) * 2.4f);
            }
            return fireMat;
        }

        static Material HotMat()
        {
            if (hotMat != null) return hotMat;
            hotMat = ProcMesh.MakeLit(new Color(1f, 0.86f, 0.35f), 0.02f, 0.6f);
            if (hotMat.HasProperty("_EmissionColor"))
            {
                hotMat.EnableKeyword("_EMISSION");
                hotMat.SetColor("_EmissionColor", new Color(1f, 0.75f, 0.2f) * 3f);
            }
            return hotMat;
        }

        static Material SmokeMat()
        {
            if (smokeMat != null) return smokeMat;
            smokeMat = ProcMesh.MakeLit(new Color(0.18f, 0.16f, 0.15f), 0f, 0.05f);
            return smokeMat;
        }
    }
}

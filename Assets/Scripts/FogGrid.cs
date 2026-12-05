using UnityEngine;

namespace Yonkers
{
    public class FogGrid
    {
        public byte[] state;
        Texture2D tex;
        Color[] pixels;
        bool dirty;

        public void Init()
        {
            int n = GameConfig.Width * GameConfig.Height;
            state = new byte[n];
            tex = new Texture2D(GameConfig.Width, GameConfig.Height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Point;
            pixels = new Color[n];
            for (int i = 0; i < n; i++) pixels[i] = Color.white;
            tex.SetPixels(pixels);
            tex.Apply(false);
        }

        public void Reset()
        {
            if (state == null) Init();
            for (int i = 0; i < state.Length; i++) state[i] = 0;
            dirty = true;
        }

        public void BeginFrame()
        {
            if (state == null) Init();
            for (int i = 0; i < state.Length; i++)
                if (state[i] == 2) state[i] = 1;
            dirty = true;
        }

        public void Reveal(int x, int z, int radius)
        {
            if (state == null) Init();
            int r2 = radius * radius;
            for (int dz = -radius; dz <= radius; dz++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    if (dx * dx + dz * dz > r2) continue;
                    int cx = x + dx;
                    int cz = z + dz;
                    if (cx < 0 || cz < 0 || cx >= GameConfig.Width || cz >= GameConfig.Height) continue;
                    state[cz * GameConfig.Width + cx] = 2;
                }
            }
            dirty = true;
        }

        public bool Visible(int x, int z)
        {
            if (state == null || x < 0 || z < 0 || x >= GameConfig.Width || z >= GameConfig.Height) return false;
            return state[z * GameConfig.Width + x] == 2;
        }

        public int VisibleCount()
        {
            if (state == null) return 0;
            int n = 0;
            for (int i = 0; i < state.Length; i++) if (state[i] == 2) n++;
            return n;
        }

        public void Push(Material mat, bool enabled)
        {
            if (tex == null) Init();
            if (mat != null)
            {
                if (mat.HasProperty("_FogOn")) mat.SetFloat("_FogOn", enabled ? 1f : 0f);
                if (mat.HasProperty("_FogMap")) mat.SetTexture("_FogMap", tex);
            }
            if (!enabled || !dirty || pixels == null) return;
            int w = GameConfig.Width;
            for (int i = 0; i < state.Length; i++)
            {
                float v = state[i] == 2 ? 1f : (state[i] == 1 ? 0.42f : 0f);
                pixels[i] = new Color(v, v, v, 1f);
            }
            tex.SetPixels(pixels);
            tex.Apply(false);
            dirty = false;
        }
    }
}

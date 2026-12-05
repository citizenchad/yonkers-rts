using UnityEngine;

namespace Yonkers
{
    public class CombatFx : MonoBehaviour
    {
        ParticleSystem[] puffs;
        ParticleSystem[] booms;
        LineRenderer[] tracers;
        float[] tracerLife;
        int puffCursor;
        int boomCursor;
        int tracerCursor;
        AudioSource source;
        AudioClip shot;
        AudioClip boom;
        float shotCd;
        public bool muted;
        Light flash;

        public void Init()
        {
            puffs = new ParticleSystem[14];
            booms = new ParticleSystem[6];
            tracers = new LineRenderer[28];
            tracerLife = new float[tracers.Length];
            for (int i = 0; i < puffs.Length; i++) puffs[i] = MakeBurst(8, 0.45f, 1.6f, 0.22f);
            for (int i = 0; i < booms.Length; i++) booms[i] = MakeBurst(18, 0.7f, 3.2f, 0.55f);
            var mat = new Material(Shader.Find("Sprites/Default"));
            if (mat.shader == null) mat = new Material(ProcMesh.LitShader());
            mat.color = ArtPalette.Tracer;
            for (int i = 0; i < tracers.Length; i++)
            {
                var go = new GameObject("Tracer");
                go.transform.SetParent(transform, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.positionCount = 2;
                lr.startWidth = 0.06f;
                lr.endWidth = 0.01f;
                lr.material = mat;
                lr.startColor = ArtPalette.Tracer;
                lr.endColor = new Color(1f, 0.4f, 0.1f, 0f);
                lr.enabled = false;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                tracers[i] = lr;
            }

            var lightGo = new GameObject("MuzzleLight");
            lightGo.transform.SetParent(transform, false);
            flash = lightGo.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.range = 7f;
            flash.intensity = 0f;
            flash.color = ArtPalette.Tracer;
            flash.shadows = LightShadows.None;

            source = gameObject.AddComponent<AudioSource>();
            source.spatialBlend = 0f;
            source.playOnAwake = false;
            shot = Noise(0.09f, 18f);
            boom = Noise(0.35f, 6f);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.M)) muted = !muted;
            float dt = Time.deltaTime;
            if (shotCd > 0f) shotCd -= dt;
            if (flash != null && flash.intensity > 0f)
                flash.intensity = Mathf.MoveTowards(flash.intensity, 0f, dt * 40f);
            for (int i = 0; i < tracers.Length; i++)
            {
                if (tracerLife[i] <= 0f) continue;
                tracerLife[i] -= dt;
                if (tracerLife[i] <= 0f) tracers[i].enabled = false;
            }
        }

        public void Puff(Vector3 pos, Color color)
        {
            var ps = puffs[puffCursor++ % puffs.Length];
            ps.transform.position = pos + Vector3.up * 0.4f;
            var main = ps.main;
            main.startColor = color;
            ps.Clear();
            ps.Play();
        }

        public void Explosion(Vector3 pos)
        {
            var ps = booms[boomCursor++ % booms.Length];
            ps.transform.position = pos + Vector3.up * 0.5f;
            var main = ps.main;
            main.startColor = new Color(1f, 0.55f, 0.2f, 0.9f);
            ps.Clear();
            ps.Play();
            Puff(pos, new Color(0.25f, 0.25f, 0.25f, 0.7f));
            if (flash != null)
            {
                flash.transform.position = pos + Vector3.up * 1f;
                flash.intensity = 4.5f;
            }
            if (GameRoot.I != null && GameRoot.I.cam != null) GameRoot.I.cam.Shake(0.07f);
            Play(boom, 0.45f, Random.Range(0.7f, 0.95f));
        }

        public void Boom(Vector3 pos)
        {
            var ps = booms[boomCursor++ % booms.Length];
            ps.transform.position = pos + Vector3.up * 0.4f;
            var main = ps.main;
            main.startColor = new Color(1f, 0.62f, 0.28f, 0.95f);
            ps.Clear();
            ps.Play();
            Puff(pos, new Color(0.22f, 0.2f, 0.18f, 0.75f));
            if (flash != null)
            {
                flash.transform.position = pos + Vector3.up * 1.2f;
                flash.intensity = 3.2f;
            }
            if (GameRoot.I != null && GameRoot.I.cam != null) GameRoot.I.cam.Shake(0.035f);
            Play(boom, 0.28f, Random.Range(0.55f, 0.75f));
        }

        public void Tracer(Vector3 from, Vector3 to)
        {
            int i = tracerCursor++ % tracers.Length;
            tracers[i].enabled = true;
            tracers[i].SetPosition(0, from);
            tracers[i].SetPosition(1, to);
            tracerLife[i] = 0.06f;
            Shot();
        }

        public void Shot()
        {
            if (shotCd > 0f) return;
            shotCd = 0.06f;
            Play(shot, 0.18f, Random.Range(0.9f, 1.12f));
        }

        void Play(AudioClip clip, float volume, float pitch)
        {
            if (muted || source == null || clip == null) return;
            source.pitch = pitch;
            source.PlayOneShot(clip, volume);
        }

        ParticleSystem MakeBurst(int count, float life, float speed, float size)
        {
            var go = new GameObject("Fx");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = life;
            main.startLifetime = life;
            main.startSpeed = speed;
            main.startSize = size;
            main.maxParticles = count + 4;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.2f;
            var color = ps.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.25f, 0.22f, 0.2f), 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            color.color = gradient;
            var sizeOver = ps.sizeOverLifetime;
            sizeOver.enabled = true;
            sizeOver.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.35f, 1f, 1.5f));
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        static AudioClip Noise(float seconds, float decay)
        {
            int rate = 22050;
            int n = Mathf.Max(1, Mathf.RoundToInt(rate * seconds));
            var clip = AudioClip.Create("sting", n, 1, rate, false);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                data[i] = (Random.value * 2f - 1f) * Mathf.Exp(-t * decay) * 0.5f;
            }
            clip.SetData(data, 0);
            return clip;
        }
    }
}

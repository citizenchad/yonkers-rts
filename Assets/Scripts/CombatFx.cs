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
        Transform[] marks;
        float[] markLife;
        int markCursor;

        public void Init()
        {
            puffs = new ParticleSystem[14];
            booms = new ParticleSystem[6];
            tracers = new LineRenderer[28];
            tracerLife = new float[tracers.Length];
            for (int i = 0; i < puffs.Length; i++) puffs[i] = MakeBurst(8, 0.45f, 1.6f, 0.22f);
            for (int i = 0; i < booms.Length; i++) booms[i] = MakeBurst(18, 0.7f, 3.2f, 0.55f);
            var mat = FxMat(ArtPalette.Tracer);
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

            marks = new Transform[12];
            markLife = new float[marks.Length];
            var markMat = FxMat(new Color(0.18f, 0.12f, 0.08f, 1f));
            for (int i = 0; i < marks.Length; i++)
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = "Scorch";
                quad.transform.SetParent(transform, false);
                quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                var col = quad.GetComponent<Collider>();
                if (col != null) Destroy(col);
                var rend = quad.GetComponent<Renderer>();
                rend.sharedMaterial = markMat;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                quad.SetActive(false);
                marks[i] = quad.transform;
            }

            source = gameObject.AddComponent<AudioSource>();
            source.spatialBlend = 0f;
            source.playOnAwake = false;
            shot = Noise(0.09f, 18f);
            boom = Noise(0.35f, 6f);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.M))
            {
                muted = !muted;
                if (GameRoot.I != null) GameRoot.I.ApplyAudio();
            }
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
            for (int i = 0; i < marks.Length; i++)
            {
                if (markLife[i] <= 0f) continue;
                markLife[i] -= dt;
                float fade = Mathf.Clamp01(markLife[i] / 4f);
                marks[i].localScale = new Vector3(1.4f + (1f - fade) * 0.4f, 1.4f + (1f - fade) * 0.4f, 1f);
                if (markLife[i] <= 0f) marks[i].gameObject.SetActive(false);
            }
        }

        public void Scorch(Vector3 pos)
        {
            int i = markCursor++ % marks.Length;
            marks[i].gameObject.SetActive(true);
            marks[i].position = pos + Vector3.up * 0.07f;
            marks[i].rotation = Quaternion.Euler(90f, Random.Range(0f, 180f), 0f);
            marks[i].localScale = new Vector3(1.5f, 1.5f, 1f);
            markLife[i] = 4.5f;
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
            Scorch(pos);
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
            Scorch(pos);
            Play(boom, 0.28f, Random.Range(0.55f, 0.75f));
        }

        public void Tracer(Vector3 from, Vector3 to)
        {
            int i = tracerCursor++ % tracers.Length;
            tracers[i].enabled = true;
            tracers[i].SetPosition(0, from);
            tracers[i].SetPosition(1, to);
            tracerLife[i] = 0.06f;
            if (flash != null && flash.intensity < 1.2f)
            {
                flash.transform.position = from;
                flash.intensity = 2.2f;
                flash.range = 4.5f;
            }
            Shot();
        }

        public void Shot()
        {
            if (shotCd > 0f) return;
            shotCd = 0.06f;
            Play(shot, 0.18f, Random.Range(0.9f, 1.12f));
        }

        public void Ui()
        {
            Play(shot, 0.07f, 1.85f);
        }

        public void Build()
        {
            Play(boom, 0.1f, 1.55f);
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
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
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
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = ProcMesh.CubeMesh();
            renderer.material = ProcMesh.MakeLit(new Color(1f, 0.55f, 0.22f), 0f, 0.2f);
            var sizeOver = ps.sizeOverLifetime;
            sizeOver.enabled = true;
            sizeOver.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.35f, 1f, 1.5f));
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        static Material FxMat(Color color)
        {
            return ProcMesh.MakeLit(color, 0.05f, 0.2f);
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

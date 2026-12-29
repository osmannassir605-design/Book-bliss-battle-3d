using UnityEngine;

namespace BookBlissBattle3D
{
    /// <summary>Lightweight pooled-look particle bursts built from primitives.
    /// No music anywhere in the game; SoundFx only plays short generated effects.</summary>
    public static class Effects
    {
        static Material cachedMaterial;

        static Material Mat(Color color)
        {
            if (cachedMaterial == null)
            {
                Shader shader = Shader.Find("Unlit/Color");
                cachedMaterial = new Material(shader);
            }
            Material m = new Material(cachedMaterial);
            m.color = color;
            return m;
        }

        public static void Burst(Vector3 position, Color color, int count, float speed, float size, float life)
        {
            for (int i = 0; i < count; i++)
            {
                GameObject p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                p.name = "Particle";
                Object.Destroy(p.GetComponent<Collider>());
                p.transform.position = position;
                p.transform.localScale = Vector3.one * size * Random.Range(0.6f, 1.4f);
                p.GetComponent<Renderer>().material = Mat(color);
                ParticleMover mover = p.AddComponent<ParticleMover>();
                mover.Velocity = Random.insideUnitSphere * speed;
                mover.Velocity.z *= 0.25f;
                mover.Life = life * Random.Range(0.6f, 1.15f);
                mover.Gravity = -6f;
            }
        }

        public static void MuzzleFlash(Vector3 position, Vector2 direction)
        {
            Burst(position, new Color(1f, 0.72f, 0.25f), 3, 2.2f, 0.13f, 0.12f);
        }

        public static void Impact(Vector3 position)
        {
            Burst(position, new Color(1f, 0.8f, 0.45f), 5, 3.2f, 0.07f, 0.32f);
        }

        public static void HitSpark(Vector3 position)
        {
            Burst(position, new Color(1f, 0.3f, 0.25f), 6, 3.6f, 0.08f, 0.35f);
        }

        public static void Explosion(Vector3 position, float scale)
        {
            Burst(position, new Color(1f, 0.55f, 0.18f), Mathf.RoundToInt(26f * scale), 8f * scale, 0.22f * scale, 0.65f);
            Burst(position, new Color(0.25f, 0.25f, 0.28f), Mathf.RoundToInt(14f * scale), 4.5f * scale, 0.3f * scale, 0.9f);
        }

        public static void JetFlame(Vector3 position)
        {
            Burst(position + Vector3.down * 0.25f, new Color(0.45f, 0.75f, 1f), 1, 1.1f, 0.16f, 0.28f);
        }

        public static void RespawnRing(Vector3 position)
        {
            Burst(position + Vector3.up * 0.6f, new Color(0.5f, 1f, 0.8f), 14, 3f, 0.1f, 0.55f);
        }

        public static void PickupGlow(Vector3 position, Color color)
        {
            Burst(position, color, 10, 2.6f, 0.1f, 0.45f);
        }
    }

    public class ParticleMover : MonoBehaviour
    {
        public Vector3 Velocity;
        public float Life = 0.5f;
        public float Gravity = -6f;
        float age;
        Vector3 startScale;

        void Start() { startScale = transform.localScale; }

        void Update()
        {
            age += Time.deltaTime;
            if (age >= Life) { Destroy(gameObject); return; }
            Velocity.y += Gravity * Time.deltaTime;
            transform.position += Velocity * Time.deltaTime;
            float t = 1f - age / Life;
            transform.localScale = startScale * t;
        }
    }

    /// <summary>Short synthesized sound effects only. There is no music in this game.</summary>
    public static class SoundFx
    {
        static AudioSource source;
        static AudioClip[] shootClips;
        static AudioClip reloadClip, explosionClip, pickupClip, deathClip, throwClip;

        static AudioSource Source
        {
            get
            {
                if (source == null)
                {
                    GameObject go = new GameObject("SoundFx");
                    Object.DontDestroyOnLoad(go);
                    source = go.AddComponent<AudioSource>();
                    source.playOnAwake = false;
                    source.volume = 0.5f;
                }
                return source;
            }
        }

        static AudioClip Tone(float startFreq, float endFreq, float seconds, float volume, bool noise)
        {
            int rate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(rate * seconds));
            float[] data = new float[samples];
            float phase = 0f;
            System.Random rng = new System.Random(1234);
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += 2f * Mathf.PI * freq / rate;
                float wave = noise ? (float)(rng.NextDouble() * 2.0 - 1.0) : Mathf.Sin(phase);
                data[i] = wave * volume * (1f - t) * (1f - t);
            }
            AudioClip clip = AudioClip.Create("fx", samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static void Ensure()
        {
            if (shootClips != null) return;
            shootClips = new[]
            {
                Tone(900f, 220f, 0.09f, 0.5f, true),
                Tone(700f, 160f, 0.08f, 0.55f, true),
                Tone(820f, 200f, 0.07f, 0.5f, true),
                Tone(420f, 90f, 0.22f, 0.8f, true),
                Tone(1200f, 140f, 0.3f, 0.85f, true),
                Tone(980f, 260f, 0.06f, 0.45f, true),
            };
            reloadClip = Tone(500f, 900f, 0.12f, 0.3f, false);
            explosionClip = Tone(160f, 35f, 0.55f, 0.95f, true);
            pickupClip = Tone(660f, 1320f, 0.14f, 0.35f, false);
            deathClip = Tone(380f, 90f, 0.35f, 0.5f, false);
            throwClip = Tone(300f, 700f, 0.12f, 0.25f, false);
        }

        public static void Shoot(int weaponIndex)
        {
            Ensure();
            Source.PlayOneShot(shootClips[Mathf.Clamp(weaponIndex, 0, shootClips.Length - 1)], 0.7f);
        }

        public static void Reload() { Ensure(); Source.PlayOneShot(reloadClip); }
        public static void Explosion() { Ensure(); Source.PlayOneShot(explosionClip); }
        public static void Pickup() { Ensure(); Source.PlayOneShot(pickupClip); }
        public static void Death() { Ensure(); Source.PlayOneShot(deathClip); }
        public static void ThrowGrenade() { Ensure(); Source.PlayOneShot(throwClip); }
    }
}

using UnityEngine;

namespace SoloLeveling.Combat
{
    public sealed class CombatFeedback : MonoBehaviour
    {
        public CameraController cameraRig;
        public ParticleSystem sparks;
        [Range(0, 1)] public float volume = .32f;
        [Range(0, .15f)] public float deflectHitStop = .065f;
        static CombatFeedback instance;
        readonly AudioSource[] voices = new AudioSource[8];
        AudioClip clang, block, hit, whoosh;
        int voice;
        float stopUntil, savedScale = 1;
        bool stopped;
        void Awake()
        {
            instance = this;
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false; voices[i].spatialBlend = 0;
            }
            clang = MakeSound("Deflect metal", .25f, 1620, .25f);
            block = MakeSound("Guard metal", .14f, 740, .42f);
            hit = MakeSound("Impact", .13f, 135, .7f);
            whoosh = MakeSound("Weapon air", .18f, 230, .95f);
        }
        static AudioClip MakeSound(string label, float duration, float frequency, float noise)
        {
            const int rate = 22050;
            var data = new float[Mathf.CeilToInt(duration * rate)];
            uint random = 1771;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate;
                random = random * 1664525u + 1013904223u;
                float n = (random & 65535) / 32768f - 1;
                float tone = Mathf.Sin(t * frequency * Mathf.PI * 2) * .6f + Mathf.Sin(t * frequency * 2.71f * Mathf.PI * 2) * .25f;
                data[i] = Mathf.Lerp(tone, n, noise) * Mathf.Exp(-t * 22) * Mathf.Min(1, t * 700);
            }
            var clip = AudioClip.Create(label, data.Length, 1, rate, false);
            clip.SetData(data, 0); return clip;
        }
        void Play(AudioClip clip, float pitch = 1)
        {
            var source = voices[voice++ % voices.Length];
            source.pitch = pitch; source.clip = clip; source.volume = volume; source.Play();
        }
        public static void Whoosh(Vector3 point, bool heavy)
        {
            if (instance) instance.Play(instance.whoosh, heavy ? .65f : 1.1f);
        }
        public static void Emit(HitResult result, Vector3 point)
        {
            if (!instance) return;
            Color color = result == HitResult.Deflected ? new Color(1, .87f, .35f) : result == HitResult.Hit ? new Color(1, .24f, .12f) : new Color(.6f, .83f, 1);
            int count = result == HitResult.Deflected || result == HitResult.Deathblow ? 30 : 12;
            instance.Burst(point, color, count);
            instance.Play(result == HitResult.Deflected || result == HitResult.Deathblow ? instance.clang : result == HitResult.Blocked ? instance.block : instance.hit);
            if (instance.cameraRig) instance.cameraRig.Shake(result == HitResult.Deflected ? .1f : .035f);
            if (result == HitResult.Deflected || result == HitResult.Deathblow) instance.HitStop();
        }
        public static void PostureBreak(Vector3 point)
        {
            if (!instance) return;
            instance.Burst(point, new Color(1, .25f, .08f), 40);
            instance.Play(instance.clang, .55f);
            if (instance.cameraRig) instance.cameraRig.Shake(.11f);
        }
        void Burst(Vector3 point, Color color, int count)
        {
            if (!sparks) return;
            for (int i = 0; i < count; i++)
            {
                var emission = new ParticleSystem.EmitParams
                {
                    position = point, velocity = Random.onUnitSphere * Random.Range(1.2f, 4.8f) + Vector3.up,
                    startColor = color, startSize = Random.Range(.025f, .075f), startLifetime = Random.Range(.12f, .38f)
                };
                sparks.Emit(emission, 1);
            }
        }
        void HitStop()
        {
            if (!stopped) { savedScale = Time.timeScale; stopped = true; }
            stopUntil = Time.unscaledTime + deflectHitStop;
            Time.timeScale = .035f;
        }
        void Update()
        {
            if (stopped && Time.unscaledTime >= stopUntil) { Time.timeScale = savedScale; stopped = false; }
        }
        void OnDisable()
        {
            if (stopped) Time.timeScale = savedScale;
            stopped = false;
            if (instance == this) instance = null;
        }
        void OnDestroy()
        {
            Destroy(clang); Destroy(block); Destroy(hit); Destroy(whoosh);
        }
    }
}

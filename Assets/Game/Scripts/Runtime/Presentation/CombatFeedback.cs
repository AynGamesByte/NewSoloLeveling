using UnityEngine;
using MoreMountains.Feedbacks;

namespace SoloLeveling.Combat
{
    public sealed class CombatFeedback : MonoBehaviour
    {
        public CameraController cameraRig;
        public ParticleSystem sparks;
        [Range(0, 1)] public float volume = .32f;
        [Range(0, .15f)] public float deflectHitStop = .065f;
        [Header("Authored Feel presets")]
        public MMF_Player hitFeedback, heavyHitFeedback, criticalFeedback, blockFeedback, deflectFeedback;
        public MMF_Player postureFeedback, deathFeedback, slamFeedback, swingFeedback, heavySwingFeedback;
        public ParticleSystem slamWave;
        [Range(0, 1)] public float cameraImpactScale = 1;
        [Range(0, 1)] public float hitStopScale = 1;
        [Header("Purchased visual impact (presentation only)")]
        public CombatVisualProfile visualProfile;
        [Min(0)] public float spectacleTier = 1;
        public bool followPlayerProgression;
        public LayerMask visualEnvironmentMask = 1 << 10;
        CharacterProgression visualProgression;
        public float CurrentSpectacleTier => followPlayerProgression && visualProgression && visualProfile
            ? visualProfile.ForLevel(visualProgression.Level) : spectacleTier;
        CombatVisualPool visualPool;
        public int ActiveVisuals => visualPool != null ? visualPool.ActiveCount : 0;
        public int VisualCapacity => visualPool != null ? visualPool.Capacity : 0;
        public static float VisualReactionScale => instance && instance.visualProfile ? instance.visualProfile.Evaluate(instance.CurrentSpectacleTier).z : 1;
        static CombatFeedback instance;
        readonly AudioSource[] voices = new AudioSource[8];
        AudioClip clang, block, hit, whoosh;
        int voice;
        float stopUntil, savedScale = 1;
        bool stopped;
        void Awake()
        {
            instance = this;
            if (!hitFeedback) InitializeLegacy();
            if (visualProfile) visualPool = new CombatVisualPool(visualProfile, transform);
        }
        void OnEnable()
        {
            instance = this;
            visualProgression = cameraRig && cameraRig.player ? cameraRig.player.GetComponent<CharacterProgression>() : null;
            // A script reload restores the component but not this managed pool cache.
            if (Application.isPlaying && visualProfile && visualPool == null)
                visualPool = new CombatVisualPool(visualProfile, transform);
        }
        void InitializeLegacy()
        {
            if (voices[0]) return;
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
            InitializeLegacy();
            var source = voices[voice++ % voices.Length];
            source.pitch = pitch; source.clip = clip; source.volume = volume; source.Play();
        }
        public static void Whoosh(Vector3 point, bool heavy, CharacterCombat source = null)
        {
            if (instance && source && instance.cameraRig && instance.cameraRig.player && source.gameObject == instance.cameraRig.player.gameObject)
            {
                var blade = source.hitDetection;
                Vector3 center = blade && blade.bladeBase && blade.bladeTip ? (blade.bladeBase.position + blade.bladeTip.position) * .5f : point;
                Quaternion plane = source.transform.rotation;
                if (blade && blade.bladeBase && blade.bladeTip)
                {
                    Vector3 normal = Vector3.Cross(blade.bladeTip.position - blade.bladeBase.position, blade.VisualBladeMotion);
                    if (normal.sqrMagnitude > .0001f)
                    {
                        normal.Normalize();
                        if (Vector3.Dot(normal, source.transform.up) < 0) normal = -normal;
                        normal = Vector3.RotateTowards(source.transform.up, normal, 35 * Mathf.Deg2Rad, 0);
                        Vector3 forward = Vector3.ProjectOnPlane(source.transform.forward, normal);
                        if (forward.sqrMagnitude > .001f) plane = Quaternion.LookRotation(forward, normal);
                    }
                }
                instance.Visual(CombatVisualEvent.Swing, center, source.transform.forward, true, heavy ? 1.18f : 1, plane);
            }
            if (instance && PlayFeel(heavy ? instance.heavySwingFeedback : instance.swingFeedback, point)) return;
            if (instance) { instance.InitializeLegacy(); instance.Play(instance.whoosh, heavy ? .65f : 1.1f); }
        }
        static bool PlayFeel(MMF_Player feedback, Vector3 point)
        {
            // MMF_Player disables its own Update while idle and re-enables on PlayFeedbacks.
            if (!feedback || !feedback.gameObject.activeInHierarchy) return false;
            feedback.PlayFeedbacks(point, 1);
            return true;
        }
        public static void Damage(CharacterCombat target, Vector3 point, float damage, bool critical, bool heavy, bool brokePosture, CharacterCombat attacker = null)
        {
            if (!instance || damage <= 0) return;
            if (target.Health.IsDead) { if (!instance.deathFeedback) Emit(HitResult.Hit, point); return; }
            if (brokePosture) return;
            instance.Visual(critical || heavy ? CombatVisualEvent.HeavyHit : CombatVisualEvent.Hit, point,
                attacker ? target.transform.position - attacker.transform.position : target.transform.forward);
            var feedback = critical ? instance.criticalFeedback : heavy ? instance.heavyHitFeedback : instance.hitFeedback;
            if (!PlayFeel(feedback, point)) Emit(HitResult.Hit, point);
        }
        public static void Defeated(Vector3 point, CharacterCombat attacker = null)
        {
            if (!instance) return;
            instance.Visual(CombatVisualEvent.Defeat, point, attacker ? point - attacker.AimPoint : Vector3.forward);
            PlayFeel(instance.deathFeedback, point);
        }
        public static void Slam(Vector3 point, float radius)
        {
            if (!instance) return;
            if (instance.slamWave) { var main = instance.slamWave.main; main.startSize = radius * 2; }
            if (!PlayFeel(instance.slamFeedback, point + Vector3.up * .08f)) instance.Burst(point, new Color(.65f, .5f, .25f), 24);
        }
        public static void Emit(HitResult result, Vector3 point, Vector3 direction = default)
        {
            if (!instance) return;
            // OnDeath has already played the authored defeat preset, including for deathblows.
            if (result == HitResult.Deathblow && instance.deathFeedback) return;
            if (result == HitResult.Deflected) instance.Visual(CombatVisualEvent.Parry, point, direction);
            var feedback = result == HitResult.Deflected ? instance.deflectFeedback : result == HitResult.Blocked ? instance.blockFeedback :
                result == HitResult.Deathblow ? instance.deathFeedback : instance.hitFeedback;
            if (PlayFeel(feedback, point)) return;
            instance.InitializeLegacy();
            Color color = result == HitResult.Deflected ? new Color(1, .87f, .35f) : result == HitResult.Hit ? new Color(1, .24f, .12f) : new Color(.6f, .83f, 1);
            int count = result == HitResult.Deflected || result == HitResult.Deathblow ? 30 : 12;
            instance.Burst(point, color, count);
            instance.Play(result == HitResult.Deflected || result == HitResult.Deathblow ? instance.clang : result == HitResult.Blocked ? instance.block : instance.hit);
            if (instance.cameraRig) instance.cameraRig.Shake(result == HitResult.Deflected ? .1f : .035f);
            if (result == HitResult.Deflected || result == HitResult.Deathblow) instance.HitStop(instance.deflectHitStop);
        }
        public static void PostureBreak(Vector3 point)
        {
            if (!instance) return;
            instance.Visual(CombatVisualEvent.PostureBreak, point, Vector3.up);
            if (PlayFeel(instance.postureFeedback, point)) return;
            instance.InitializeLegacy();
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
        public static void ImpactAt(Vector3 point, float cameraShake, float hitStop)
        { if (instance) instance.PlayImpact(point, cameraShake, hitStop); }
        public void PlayImpact(Vector3 point, float cameraShake, float hitStop)
        {
            float distance = cameraRig && cameraRig.player ? Vector3.Distance(cameraRig.player.transform.position, point) : 0;
            float nearby = 1 - Mathf.InverseLerp(4, 18, distance);
            if (nearby <= 0) return;
            // Authored Feel still owns hit-stop. The visual profile supplies the directional
            // camera accent, avoiding a second shake layered over the same contact.
            if (cameraRig && !visualProfile) cameraRig.Shake(cameraShake * cameraImpactScale * nearby);
            HitStop(hitStop * hitStopScale * nearby);
        }
        public static void DeathLanding(Vector3 point)
        {
            if (instance) instance.Visual(CombatVisualEvent.Landing, point, Vector3.forward, false);
        }

        void Visual(CombatVisualEvent kind, Vector3 point, Vector3 direction, bool camera = true, float size = 1, Quaternion? swingPlane = null)
        {
            if (!visualProfile || visualPool == null) return;
            var accent = visualProfile.Find(kind);
            if (accent == null) return;
            float distance = cameraRig && cameraRig.player ? Vector3.Distance(cameraRig.player.transform.position, point) : 0;
            float nearby = 1 - Mathf.InverseLerp(4, 18, distance);
            if (nearby <= 0) return;
            float power = CurrentSpectacleTier;
            Vector3 tier = visualProfile.Evaluate(power);
            direction.y = 0;
            if (direction.sqrMagnitude < .001f) direction = cameraRig ? cameraRig.LookRotation * Vector3.forward : Vector3.forward;
            Quaternion facing = Quaternion.LookRotation(direction.normalized);
            foreach (var layer in accent.layers)
            {
                if (power < layer.minimumTier) continue;
                Vector3 anchor = point;
                if (layer.onGround)
                {
                    if (!Physics.Raycast(point + Vector3.up * .5f, Vector3.down, out var ground, 6,
                        visualEnvironmentMask, QueryTriggerInteraction.Ignore)) continue;
                    anchor = ground.point;
                }
                Quaternion orientation = layer.faceCamera && cameraRig ? cameraRig.transform.rotation : swingPlane ?? facing;
                float reveal = layer.minimumTier > 0 ? Mathf.SmoothStep(.25f, 1, Mathf.InverseLerp(layer.minimumTier, layer.minimumTier + .35f, power)) : 1;
                visualPool.Play(layer, anchor, layer.onGround ? Quaternion.identity : orientation, tier.x * size * reveal);
            }
            if (camera && cameraRig)
            {
                float intensity = tier.y * cameraImpactScale * nearby;
                float side = Vector3.Dot(direction, cameraRig.LookRotation * Vector3.right) < 0 ? -1 : 1;
                cameraRig.Impact(direction, accent.kick * intensity, accent.zoom * intensity,
                    accent.roll * side * intensity, accent.duration);
            }
        }
        void HitStop(float duration)
        {
            if (duration <= 0 || Time.timeScale <= 0) return;
            if (!stopped) { savedScale = Time.timeScale; stopped = true; }
            stopUntil = Mathf.Max(stopUntil, Time.unscaledTime + Mathf.Min(.09f, duration));
            Time.timeScale = Mathf.Min(Time.timeScale, .035f);
        }
        void Update()
        {
            visualPool?.Tick();
            if (stopped && Time.unscaledTime >= stopUntil)
            { if (Time.timeScale > 0) Time.timeScale = savedScale; stopped = false; }
        }
        void OnDisable()
        {
            if (stopped && Time.timeScale > 0) Time.timeScale = savedScale;
            stopped = false;
            visualPool?.Clear();
            if (instance == this) instance = null;
        }
        void OnDestroy()
        {
            Destroy(clang); Destroy(block); Destroy(hit); Destroy(whoosh);
        }
    }
}

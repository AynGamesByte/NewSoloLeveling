using UnityEngine;
using MoreMountains.Feedbacks;

namespace SoloLeveling.Combat
{
    [DefaultExecutionOrder(75)]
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
        [Header("Enemy ground impact camera")]
        [Range(0, 1)] public float slamOutsideCameraRatio = .45f;
        [Min(1)] public float slamCameraFalloffDistance = 12;
        public int SlamCameraCount { get; private set; }
        public float LastSlamCameraStrength { get; private set; }
        public bool LastSlamCameraInside { get; private set; }
        [Header("Crowd impact rhythm")]
        [Tooltip("Maximum real-time hit-stop window for one player swing, including stronger follow-up contacts.")]
        [Range(.02f, .12f)] public float swingHitStopBudget = .075f;
        public int SwingAccentCount { get; private set; }
        public float HitStopEndsAt => stopUntil;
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
        public float LastHitStopDuration { get; private set; }
        public static float VisualReactionScale => instance && instance.visualProfile ? instance.visualProfile.Evaluate(instance.CurrentSpectacleTier).z : 1;
        static CombatFeedback instance;
        readonly AudioSource[] voices = new AudioSource[8];
        AudioClip clang, block, hit, whoosh;
        int voice;
        float stopUntil, savedScale = 1;
        bool stopped;
        float feedbackStopMultiplier = 1;
        bool feedbackImpactAllowed = true;
        float feedbackStopDeadline = float.PositiveInfinity;
        CharacterCombat contactSource, swingSource;
        uint accentSequence;
        CharacterCombat lastSlamSource;
        uint lastSlamSequence;
        int swingPriority;
        float swingStopDeadline;
        PlayerController locomotionPlayer;
        CharacterCombat locomotionCombat;
        uint seenMoveStart, seenJump, seenLanding, seenDodge;
        float nextMovementPuff;
        CharacterCombat avoidedBy;
        uint avoidedDodge;
        public int DodgeAvoidanceCount { get; private set; }
        public int ThreatCueCount { get; private set; }
        public int RedirectedThreatCueCount { get; private set; }
        public Vector3 LastThreatCuePoint { get; private set; }
        public int GroundCutCount { get; private set; }

        public static void DodgeAvoided(CharacterCombat defender, Vector3 point, CharacterCombat attacker)
        {
            if (!instance || !defender || !attacker || !defender.IsDodgeInvulnerable
                || !instance.cameraRig || !instance.cameraRig.player || defender.gameObject != instance.cameraRig.player.gameObject
                || attacker.team == defender.team) return;
            if (instance.avoidedBy == defender && instance.avoidedDodge == defender.DodgeSequence) return;
            instance.avoidedBy = defender; instance.avoidedDodge = defender.DodgeSequence;
            instance.DodgeAvoidanceCount++;
            float scale = instance.visualProfile ? instance.visualProfile.Evaluate(instance.CurrentSpectacleTier).x : 1;
            instance.Visual(CombatVisualEvent.DodgeAvoided, point, defender.DodgeWorldDirection, false, 1 / Mathf.Max(.1f, scale));
        }

        public static void ThreatCue(CharacterCombat source, Vector3 point, Vector3 direction, float strength)
        {
            if (!instance || !source || !instance.cameraRig || !instance.cameraRig.player || source.Health.IsDead) return;
            var player = instance.cameraRig.player;
            float warningDistance = 8;
            if (source.IsBrainrot && source.IsAttacking && source.CurrentAttack.animatorState == "BullRush")
            {
                var rush = source.GetComponent<BrainrotEnemy>();
                warningDistance = rush.tuning ? Mathf.Max(8, rush.tuning.rushWarningDistance) : 16;
            }
            if ((source.transform.position - player.transform.position).sqrMagnitude > warningDistance * warningDistance) return;
            int ahead = 0; float distance = (source.transform.position - player.transform.position).sqrMagnitude;
            foreach (var other in CharacterCombat.All)
            {
                if (!other || other == source || other.team != source.team || other.Health.IsDead || !other.IsAttacking) continue;
                float otherDistance = (other.transform.position - player.transform.position).sqrMagnitude;
                if (otherDistance < distance || Mathf.Approximately(otherDistance, distance) && other.GetInstanceID() < source.GetInstanceID())
                    if (++ahead >= 2) return;
            }
            var lens = instance.cameraRig.GetComponent<Camera>();
            if (lens)
            {
                Vector3 screen = lens.WorldToViewportPoint(point);
                if (screen.z <= 0 || screen.x < -.1f || screen.x > 1.1f || screen.y < -.1f || screen.y > 1.1f)
                {
                    var enemy = source.GetComponent<BrainrotEnemy>();
                    var defender = player.GetComponent<CharacterCombat>();
                    if (!enemy || !enemy.freeflowPressure || enemy.Target != defender
                        || source.hitDetection.Obstructed(source, defender)) return;
                    // The same pooled world glint is placed by the visible shoulder.
                    // This warns about a rear/flank attack without rotating the camera
                    // or adding a runtime HUD. The side still follows the actual source.
                    Vector3 incoming = source.transform.position - player.transform.position;
                    float side = Vector3.Dot(lens.transform.right, incoming) < 0 ? -1 : 1;
                    Vector3 anchor = lens.WorldToViewportPoint(defender.AimPoint);
                    if (anchor.z <= lens.nearClipPlane) return;
                    Vector3 viewport = new Vector3(Mathf.Clamp(anchor.x + side * .14f, .12f, .88f),
                        Mathf.Clamp(anchor.y + .1f, .18f, .78f), Mathf.Max(lens.nearClipPlane + .5f, anchor.z - .25f));
                    point = lens.ViewportToWorldPoint(viewport);
                    direction = incoming.sqrMagnitude > .001f ? incoming.normalized : direction;
                    instance.RedirectedThreatCueCount++;
                }
            }
            instance.ThreatCueCount++;
            instance.LastThreatCuePoint = point;
            float scale = instance.visualProfile ? instance.visualProfile.Evaluate(instance.CurrentSpectacleTier).x : 1;
            instance.Visual(CombatVisualEvent.ThreatCue, point, direction, false, Mathf.Clamp(strength, .7f, 1.3f) / Mathf.Max(.1f, scale));
        }

        // HitDetection brackets synchronous posture/death notifications as well as Damage.
        // Returning the previous context keeps nested contact calls safe without allocations.
        internal static CharacterCombat BeginContact(CharacterCombat source)
        {
            if (!instance) return null;
            var previous = instance.contactSource; instance.contactSource = source; return previous;
        }
        internal static void EndContact(CharacterCombat previous)
        { if (instance) instance.contactSource = previous; }

        bool ClaimSwingAccent(CharacterCombat source, int priority, out float stopDeadline)
        {
            stopDeadline = float.PositiveInfinity;
            if (!source || !source.IsAttacking || !cameraRig || !cameraRig.player
                || source.gameObject != cameraRig.player.gameObject) return true;
            if (swingSource != source || accentSequence != source.AttackSequence)
            {
                swingSource = source; accentSequence = source.AttackSequence;
                swingPriority = 0; SwingAccentCount = 0;
                swingStopDeadline = Time.unscaledTime + swingHitStopBudget;
            }
            stopDeadline = swingStopDeadline;
            if (priority <= swingPriority) return false;
            swingPriority = priority; SwingAccentCount++; return true;
        }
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
            locomotionPlayer = cameraRig ? cameraRig.player : null;
            locomotionCombat = locomotionPlayer ? locomotionPlayer.GetComponent<CharacterCombat>() : null;
            SyncLocomotionSequences();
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
                var beat = instance.Beat(source);
                var weapon = instance.visualProfile ? instance.visualProfile.ForWeapon(source.weapon) : null;
                instance.Visual(CombatVisualEvent.Swing, center, StrikeDirection(source, source.transform.forward), true,
                    (heavy ? 1.18f : 1) * (beat?.arc ?? 1) * (weapon?.arc ?? 1), BladePlane(source), (beat?.camera ?? 1) * (weapon?.camera ?? 1),
                    (beat?.releaseDelay ?? 0) + (weapon?.releaseDelay ?? 0), source, shape: weapon?.arcShape);
                bool finisher = !source.IsAirAttack && source.ComboIndex == source.weapon.LightAttackCount - 1;
                if ((heavy || finisher) && instance.cameraRig.player.Grounded)
                {
                    Vector3 groundPoint = source.transform.position + source.transform.forward * .8f;
                    if (Physics.Raycast(groundPoint + Vector3.up, Vector3.down, out var ground, 1.6f,
                        instance.visualEnvironmentMask, QueryTriggerInteraction.Ignore))
                    {
                        instance.GroundCutCount++;
                        float scale = instance.visualProfile ? instance.visualProfile.Evaluate(instance.CurrentSpectacleTier).x : 1;
                        instance.Visual(CombatVisualEvent.GroundCut, ground.point, source.transform.forward, false,
                            (heavy ? 1 : .8f) / Mathf.Max(.1f, scale));
                    }
                }
            }
            if (instance && PlayFeel(heavy ? instance.heavySwingFeedback : instance.swingFeedback, point)) return;
            if (instance) { instance.InitializeLegacy(); instance.Play(instance.whoosh, heavy ? .65f : 1.1f); }
        }
        internal static Quaternion BladePlane(CharacterCombat source)
        {
            var blade = source.hitDetection;
            if (blade && blade.bladeBase && blade.bladeTip)
            {
                Vector3 normal = Vector3.Cross(blade.bladeTip.position - blade.bladeBase.position, blade.VisualBladeMotion);
                if (normal.sqrMagnitude > .0001f)
                {
                    normal.Normalize();
                    if (Vector3.Dot(normal, source.transform.up) < 0) normal = -normal;
                    normal = Vector3.RotateTowards(source.transform.up, normal, 75 * Mathf.Deg2Rad, 0);
                    Vector3 forward = Vector3.ProjectOnPlane(source.transform.forward, normal);
                    if (forward.sqrMagnitude > .001f) return Quaternion.LookRotation(forward, normal);
                }
            }
            return source.transform.rotation;
        }
        static Vector3 StrikeDirection(CharacterCombat source, Vector3 fallback)
        {
            var blade = source ? source.hitDetection : null;
            return source && source.IsAttacking && blade && blade.VisualBladeMotion.sqrMagnitude > .000001f
                ? blade.VisualBladeMotion.normalized : fallback;
        }
        CombatVisualProfile.ComboBeat Beat(CharacterCombat source)
        {
            if (!visualProfile || !source || !source.IsAttacking || source.IsHeavyAttack || source.IsAirAttack
                || !cameraRig || !cameraRig.player || source.gameObject != cameraRig.player.gameObject
                || visualProfile.comboBeats == null || visualProfile.comboBeats.Length == 0) return null;
            int count = source.weapon.LightAttackCount;
            int beat = count <= 1 ? 1 : source.ComboIndex <= 0 ? 0 : source.ComboIndex == count - 1 ? 2 : 1;
            return visualProfile.comboBeats[Mathf.Min(beat, visualProfile.comboBeats.Length - 1)];
        }
        static bool PlayFeel(MMF_Player feedback, Vector3 point, float stopMultiplier = 1,
            bool impact = true, float stopDeadline = float.PositiveInfinity)
        {
            // MMF_Player disables its own Update while idle and re-enables on PlayFeedbacks.
            if (!feedback || !feedback.gameObject.activeInHierarchy) return false;
            float previous = instance ? instance.feedbackStopMultiplier : 1;
            bool previousImpact = instance && instance.feedbackImpactAllowed;
            float previousDeadline = instance ? instance.feedbackStopDeadline : float.PositiveInfinity;
            if (instance)
            {
                instance.feedbackStopMultiplier = stopMultiplier;
                instance.feedbackImpactAllowed = previousImpact && impact;
                instance.feedbackStopDeadline = Mathf.Min(previousDeadline, stopDeadline);
            }
            try { feedback.PlayFeedbacks(point, 1); }
            finally
            {
                if (instance)
                {
                    instance.feedbackStopMultiplier = previous;
                    instance.feedbackImpactAllowed = previousImpact;
                    instance.feedbackStopDeadline = previousDeadline;
                }
            }
            return true;
        }
        public static void Damage(CharacterCombat target, Vector3 point, float damage, bool critical, bool heavy, bool brokePosture,
            CharacterCombat attacker = null, bool areaImpact = false)
        {
            if (!instance || damage <= 0) return;
            if (target.Health.IsDead) { if (!instance.deathFeedback) Emit(HitResult.Hit, point); return; }
            if (brokePosture && !areaImpact) return;
            var beat = instance.Beat(attacker);
            var weapon = instance.visualProfile && attacker ? instance.visualProfile.ForWeapon(attacker.weapon) : null;
            bool finisher = beat != null && attacker.weapon.LightAttackCount > 1
                && attacker.ComboIndex == attacker.weapon.LightAttackCount - 1;
            bool mainAccent = instance.ClaimSwingAccent(attacker, critical || heavy || finisher ? 2 : 1, out float stopDeadline);
            // The landing already supplied the radial camera response, including for
            // jump evasions. HP contact keeps its VFX and hit-stop without a second kick.
            bool landingOwnsCamera = areaImpact && attacker && instance.lastSlamSource == attacker
                && instance.lastSlamSequence == attacker.AttackSequence;
            instance.Visual(areaImpact ? CombatVisualEvent.SlamHit : critical || heavy || finisher ? CombatVisualEvent.HeavyHit : CombatVisualEvent.Hit, point,
                areaImpact ? Vector3.down : StrikeDirection(attacker, attacker ? target.transform.position - attacker.transform.position : target.transform.forward),
                camera: mainAccent && !landingOwnsCamera, size: (beat?.impact ?? 1) * (weapon?.impact ?? 1), cameraScale: (beat?.camera ?? 1) * (weapon?.camera ?? 1),
                releaseDelay: (beat?.releaseDelay ?? 0) + (weapon?.releaseDelay ?? 0));
            var feedback = critical ? instance.criticalFeedback : heavy ? instance.heavyHitFeedback : instance.hitFeedback;
            if (!PlayFeel(feedback, point, (areaImpact ? 1.4f : beat?.hitStop ?? 1) * (weapon?.hitStop ?? 1), mainAccent, stopDeadline))
                Emit(HitResult.Hit, point);
        }
        public static void Defeated(Vector3 point, CharacterCombat attacker = null)
        {
            if (!instance) return;
            Vector3 launch = attacker ? point - attacker.AimPoint : Vector3.forward;
            launch.y = 0;
            bool mainAccent = instance.ClaimSwingAccent(attacker, 4, out float stopDeadline);
            instance.Visual(CombatVisualEvent.Defeat, point, StrikeDirection(attacker, launch),
                camera: mainAccent, cinematicFocus: point + launch.normalized * 1.2f);
            PlayFeel(instance.deathFeedback, point, impact: mainAccent, stopDeadline: stopDeadline);
        }
        public static void Slam(Vector3 point, float radius, CharacterCombat source = null)
        {
            if (!instance) return;
            if (source)
            {
                if (instance.lastSlamSource == source && instance.lastSlamSequence == source.AttackSequence) return;
                instance.lastSlamSource = source; instance.lastSlamSequence = source.AttackSequence;
            }
            float scale = instance.visualProfile ? instance.visualProfile.Evaluate(instance.CurrentSpectacleTier).x : 1;
            // The ground shockwave follows the actual AoE radius, independently of player spectacle.
            instance.Visual(CombatVisualEvent.SlamGround, point, Vector3.down, camera: false, size: radius / (3 * Mathf.Max(.1f, scale)));
            if (instance.slamWave) { var main = instance.slamWave.main; main.startSize = radius * 2; }
            instance.SlamCamera(point, radius);
            // A landing is felt even without damage, but a successful jump never freezes time.
            if (!PlayFeel(instance.slamFeedback, point + Vector3.up * .08f, impact: false)) instance.Burst(point, new Color(.65f, .5f, .25f), 24);
        }
        static bool NearbyEnemyAccent(CharacterCombat source)
            => instance && source && instance.cameraRig && instance.cameraRig.player
                && (source.transform.position - instance.cameraRig.player.transform.position).sqrMagnitude < 22 * 22;
        public static void EnemyDash(CharacterCombat source, Vector3 direction)
        {
            if (!NearbyEnemyAccent(source)) return;
            // Existing bounded pool, one ribbon at takeoff; no per-frame trails
            // or camera accents for the surrounding crowd.
            instance.Visual(CombatVisualEvent.DodgeBurst, source.transform.position + Vector3.up * .12f,
                direction, camera: false, size: .65f, source: source);
        }
        public static void EnemyImpact(CharacterCombat source)
        {
            if (!NearbyEnemyAccent(source)) return;
            instance.Visual(CombatVisualEvent.PlayerLanding, source.transform.position + Vector3.up * .06f,
                Vector3.down, camera: false, size: .8f);
        }
        void SlamCamera(Vector3 point, float radius)
        {
            LastSlamCameraStrength = 0; LastSlamCameraInside = false;
            if (!cameraRig || !cameraRig.isActiveAndEnabled || !cameraRig.player
                || float.IsNaN(radius) || float.IsInfinity(radius) || radius <= 0) return;
            Vector3 radial = cameraRig.player.transform.position - point; radial.y = 0;
            float distance = radial.magnitude;
            if (float.IsNaN(distance) || float.IsInfinity(distance)) return;
            bool inside = distance <= radius;
            float influence = inside ? 1 : Mathf.Clamp01(slamOutsideCameraRatio) *
                (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(radius, radius + Mathf.Max(1, slamCameraFalloffDistance), distance)));
            float intensity = influence * Mathf.Clamp01(cameraImpactScale);
            LastSlamCameraInside = inside; LastSlamCameraStrength = intensity;
            if (intensity <= .0001f) return;
            // Enemy impact strength must not depend on how far the player has levelled.
            // Reuse the authored heavy contact preset and the camera's bounded envelope.
            var accent = visualProfile ? visualProfile.Find(CombatVisualEvent.SlamHit) : null;
            float side = Vector3.Dot(radial, cameraRig.LookRotation * Vector3.right) < 0 ? -1 : 1;
            cameraRig.Impact(Vector3.down + radial.normalized * .2f,
                (accent != null ? accent.kick : .23f) * intensity,
                (accent != null ? accent.zoom : 6) * intensity,
                (accent != null ? accent.roll : 1.2f) * side * intensity,
                accent != null ? accent.duration : .4f);
            cameraRig.Shake((accent != null ? accent.shake : .12f) * intensity);
            SlamCameraCount++;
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
            bool mainAccent = instance.ClaimSwingAccent(instance.contactSource, 3, out float stopDeadline);
            instance.Visual(CombatVisualEvent.PostureBreak, point, Vector3.up, camera: mainAccent);
            if (PlayFeel(instance.postureFeedback, point, impact: mainAccent, stopDeadline: stopDeadline)) return;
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
            if (!feedbackImpactAllowed) return;
            float distance = cameraRig && cameraRig.player ? Vector3.Distance(cameraRig.player.transform.position, point) : 0;
            float nearby = 1 - Mathf.InverseLerp(4, 18, distance);
            if (nearby <= 0) return;
            // Authored Feel still owns hit-stop. The visual profile supplies the directional
            // camera accent, avoiding a second shake layered over the same contact.
            if (cameraRig && !visualProfile) cameraRig.Shake(cameraShake * cameraImpactScale * nearby);
            HitStop(hitStop * feedbackStopMultiplier * hitStopScale * nearby);
        }
        public static void DeathLanding(Vector3 point)
        {
            if (instance) instance.Visual(CombatVisualEvent.Landing, point, Vector3.forward, false);
        }

        public static void WallImpact(Vector3 point, Vector3 normal)
        {
            if (instance) instance.Visual(CombatVisualEvent.WallImpact, point, -normal);
        }

        void Visual(CombatVisualEvent kind, Vector3 point, Vector3 direction, bool camera = true, float size = 1,
            Quaternion? swingPlane = null, float cameraScale = 1, float releaseDelay = 0, CharacterCombat source = null,
            Vector3? cinematicFocus = null, Vector3? shape = null)
        {
            if (!visualProfile || visualPool == null) return;
            var accent = visualProfile.Find(kind);
            if (accent == null) return;
            float distance = cameraRig && cameraRig.player ? Vector3.Distance(cameraRig.player.transform.position, point) : 0;
            float nearby = 1 - Mathf.InverseLerp(4, 18, distance);
            if (nearby <= 0) return;
            float power = CurrentSpectacleTier;
            Vector3 tier = visualProfile.Evaluate(power);
            if (direction.sqrMagnitude < .001f) direction = cameraRig ? cameraRig.LookRotation * Vector3.forward : Vector3.forward;
            Vector3 flatDirection = Vector3.ProjectOnPlane(direction, Vector3.up);
            Quaternion facing = Quaternion.LookRotation(flatDirection.sqrMagnitude > .001f ? flatDirection.normalized : Vector3.forward);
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
                visualPool.Play(layer, anchor, layer.onGround ? Quaternion.identity : orientation, tier.x * size * reveal,
                    releaseDelay, source, shape);
            }
            if (camera && cameraRig)
            {
                float intensity = tier.y * cameraImpactScale * nearby * cameraScale;
                float side = Vector3.Dot(direction, cameraRig.LookRotation * Vector3.right) < 0 ? -1 : 1;
                cameraRig.Impact(direction, accent.kick * intensity, accent.zoom * intensity,
                    accent.roll * side * intensity, accent.duration,
                    kind == CombatVisualEvent.Defeat ? cinematicFocus : null,
                    kind == CombatVisualEvent.Defeat ? .1f : 0);
                if (accent.shake > 0) cameraRig.Shake(accent.shake * intensity);
            }
        }
        void HitStop(float duration)
        {
            duration = Mathf.Min(duration, feedbackStopDeadline - Time.unscaledTime);
            if (duration <= 0 || Time.timeScale <= 0) return;
            LastHitStopDuration = Mathf.Min(.09f, duration);
            if (!stopped) { savedScale = Time.timeScale; stopped = true; }
            stopUntil = Mathf.Max(stopUntil, Time.unscaledTime + LastHitStopDuration);
            Time.timeScale = Mathf.Min(Time.timeScale, .035f);
        }
        void Update()
        {
            if (stopped && Time.unscaledTime >= stopUntil)
            { if (Time.timeScale > 0) Time.timeScale = savedScale; stopped = false; }
        }
        void SyncLocomotionSequences()
        {
            if (!locomotionPlayer || !locomotionCombat) return;
            seenMoveStart = locomotionPlayer.MovementStartSequence;
            seenJump = locomotionPlayer.JumpSequence;
            seenLanding = locomotionPlayer.LandingSequence;
            seenDodge = locomotionCombat.DodgeSequence;
        }
        void TickLocomotion()
        {
            if (!locomotionPlayer || !locomotionCombat) return;
            if (!locomotionPlayer.isActiveAndEnabled || locomotionPlayer.UIInputBlocked || locomotionCombat.Health.IsDead)
            { SyncLocomotionSequences(); return; }
            Vector3 point = locomotionPlayer.transform.position;
            Vector3 direction = locomotionPlayer.AttackMovementIntent.sqrMagnitude > .001f
                ? locomotionPlayer.AttackMovementIntent : locomotionPlayer.transform.forward;
            // Movement feedback stays compact and independent of progression spectacle.
            float tierScale = visualProfile ? visualProfile.Evaluate(CurrentSpectacleTier).x : 1;
            float neutralScale = 1 / Mathf.Max(.1f, tierScale);
            if (seenMoveStart != locomotionPlayer.MovementStartSequence && locomotionPlayer.Grounded
                && Time.unscaledTime >= nextMovementPuff)
            {
                Visual(CombatVisualEvent.MoveStart, point, direction, false, neutralScale);
                nextMovementPuff = Time.unscaledTime + .16f;
            }
            if (seenJump != locomotionPlayer.JumpSequence)
                Visual(CombatVisualEvent.JumpTakeoff, point, direction, false, neutralScale);
            if (seenLanding != locomotionPlayer.LandingSequence && locomotionPlayer.LastLandingSpeed > 3)
            {
                float force = Mathf.InverseLerp(4, 16, locomotionPlayer.LastLandingSpeed);
                Visual(CombatVisualEvent.PlayerLanding, point, direction, false, neutralScale * Mathf.Lerp(.65f, 1.1f, force));
                if (locomotionPlayer.LastLandingSpeed > 14 && cameraRig)
                    cameraRig.Impact(Vector3.down, .015f * force, .3f * force, 0, .18f);
            }
            if (seenDodge != locomotionCombat.DodgeSequence && locomotionCombat.IsDodging)
                Visual(CombatVisualEvent.DodgeBurst, point, locomotionCombat.DodgeWorldDirection, false,
                    neutralScale, source: locomotionCombat);
            SyncLocomotionSequences();
        }
        void LateUpdate() { TickLocomotion(); visualPool?.Tick(); }
        void OnDisable()
        {
            if (stopped && Time.timeScale > 0) Time.timeScale = savedScale;
            stopped = false;
            contactSource = null; swingSource = null; swingPriority = 0; SwingAccentCount = 0;
            visualPool?.Clear();
            if (instance == this) instance = null;
        }
        void OnDestroy()
        {
            Destroy(clang); Destroy(block); Destroy(hit); Destroy(whoosh);
        }
    }
}

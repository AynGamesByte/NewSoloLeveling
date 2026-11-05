using System;
using UnityEngine;

namespace SoloLeveling.Combat
{
    public enum CombatVisualEvent { Swing, Hit, HeavyHit, Parry, PostureBreak, Defeat, Landing }

    [CreateAssetMenu(menuName = "Combat/Visual Impact Profile")]
    public sealed class CombatVisualProfile : ScriptableObject
    {
        [Serializable]
        public sealed class Layer
        {
            public GameObject prefab;
            [Min(.01f)] public float size = 1;
            [Min(0)] public float delay;
            [Min(.05f)] public float lifetime = .8f;
            public Vector3 rotation;
            public Vector3 offset;
            public bool faceCamera;
            [Min(0)] public float minimumTier;
            public bool onGround;
            [Range(1, 12)] public int poolSize = 4;
        }

        [Serializable]
        public sealed class Accent
        {
            public CombatVisualEvent kind;
            public Layer[] layers = Array.Empty<Layer>();
            [Range(0, .24f)] public float kick = .07f;
            [Range(-7, 7)] public float zoom = 2;
            [Range(-2.5f, 2.5f)] public float roll = .3f;
            [Range(.12f, .65f)] public float duration = .26f;
        }

        [Serializable]
        public sealed class Tier
        {
            public string name;
            [Range(.5f, 3.5f)] public float vfx = 1;
            [Range(0, 1.5f)] public float camera = 1;
            [Range(.5f, 2.2f)] public float reaction = 1;
        }

        public Accent[] accents = Array.Empty<Accent>();
        public Tier[] tiers = { new Tier { name = "Awakened" } };
        [Header("Optional progression binding; presentation units remain independent of levels")]
        public AnimationCurve levelToSpectacle = AnimationCurve.Linear(1, 0, 61, 3);

        public float ForLevel(int level) => Mathf.Clamp(levelToSpectacle != null
            ? levelToSpectacle.Evaluate(Mathf.Max(1, level)) : 0, 0, Mathf.Max(0, (tiers?.Length ?? 0) - 1));

        public Accent Find(CombatVisualEvent kind)
        {
            foreach (var accent in accents) if (accent.kind == kind) return accent;
            return null;
        }

        // Presentation units, deliberately independent of XP, damage and contact geometry.
        public Vector3 Evaluate(float tier)
        {
            if (tiers == null || tiers.Length == 0) return Vector3.one;
            tier = float.IsNaN(tier) || float.IsInfinity(tier) ? 0 : Mathf.Clamp(tier, 0, tiers.Length - 1);
            int a = Mathf.FloorToInt(tier), b = Mathf.Min(a + 1, tiers.Length - 1);
            var low = tiers[a]; var high = tiers[b];
            return Vector3.Lerp(new Vector3(low.vfx, low.camera, low.reaction),
                new Vector3(high.vfx, high.camera, high.reaction), tier - a);
        }
    }
}

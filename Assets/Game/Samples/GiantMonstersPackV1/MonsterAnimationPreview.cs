using UnityEngine;
using UnityEngine.UI;

namespace SoloLeveling.Samples
{
    // Controls only the animators explicitly assigned in the monster showcase scene.
    public sealed class MonsterAnimationPreview : MonoBehaviour
    {
        static readonly string[] Animations =
        {
            "Idle", "Walk", "Run", "Attack", "Skill", "Roar", "Hit", "Death", "Spawn"
        };

        public Animator[] monsters;
        public Text animationLabel;
        int currentIndex;

        public string CurrentAnimation => Animations[currentIndex];

        void Start() => ReplayAnimation();

        public void NextAnimation()
        {
            currentIndex = (currentIndex + 1) % Animations.Length;
            ReplayAnimation();
        }

        public void ReplayAnimation()
        {
            int state = Animator.StringToHash("Base Layer." + CurrentAnimation);
            foreach (var animator in monsters)
            {
                if (!animator || !animator.isActiveAndEnabled || !animator.HasState(0, state)) continue;
                animator.Play(state, 0, 0f);
                animator.Update(0f);
            }
            RefreshLabel();
        }

        public void RefreshLabel()
        {
            if (animationLabel) animationLabel.text = $"{CurrentAnimation}   ({currentIndex + 1} / {Animations.Length})";
        }
    }
}

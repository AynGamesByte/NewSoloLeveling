using UnityEngine;

namespace SoloLeveling.Combat
{
    public sealed class CombatAnimationController : MonoBehaviour
    {
        public Animator animator;
        public AnimationClip guardReaction;
        public AnimationClip hitReaction;
        public Transform visual;
        static readonly int MoveSpeed = Animator.StringToHash("MoveSpeed");
        static readonly int Grounded = Animator.StringToHash("Grounded");
        static readonly int Guarding = Animator.StringToHash("Guarding");
        static readonly int AttackSpeed = Animator.StringToHash("AttackSpeed");
        static readonly int DodgeSpeed = Animator.StringToHash("DodgeSpeed");
        static readonly int Action = Animator.StringToHash("Action");
        int attackHash;
        Quaternion initialRotation;
        void Awake()
        {
            initialRotation = visual.localRotation;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }
        public void Locomotion(float speed, bool grounded, bool guarding)
        {
            animator.SetFloat(MoveSpeed, speed, .09f, Time.deltaTime);
            animator.SetBool(Grounded, grounded);
            animator.SetBool(Guarding, guarding);
        }
        public void StartAttack(AttackDefinition attack, float speed)
        {
            attackHash = Animator.StringToHash("Base Layer." + attack.animatorState);
            animator.SetBool(Action, true);
            SetAttackSpeed(speed * attack.playbackSpeed);
            // State is evaluated immediately, so the first sample cannot read the previous attack.
            animator.CrossFadeInFixedTime(attackHash, .055f, 0, 0);
        }
        public void SetAttackSpeed(float value) => animator.SetFloat(AttackSpeed, Mathf.Max(.05f, value));
        public bool StartDodge(DodgeDirection direction, AnimationClip clip, float duration)
        {
            string state = direction == DodgeDirection.Backward ? "DodgeBackward" : direction == DodgeDirection.Left ? "DodgeLeft" :
                direction == DodgeDirection.Right ? "DodgeRight" : "DodgeForward";
            int hash = Animator.StringToHash("Base Layer." + state);
            if (!clip || !animator.HasState(0, hash)) return false;
            animator.SetFloat(DodgeSpeed, clip.length / Mathf.Max(.15f, duration));
            animator.SetBool(Action, true);
            animator.CrossFadeInFixedTime(hash, .045f, 0, 0);
            return true;
        }
        public bool TryAttackTime(out float normalized)
        {
            var state = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
            normalized = state.normalizedTime;
            return state.fullPathHash == attackHash;
        }
        public void Reaction(bool guard) { animator.SetBool(Action, true); animator.CrossFadeInFixedTime(guard ? "GuardReaction" : "HitReaction", .035f, 0, 0); }
        public void Broken() { animator.SetBool(Action, true); animator.CrossFadeInFixedTime("Broken", .06f, 0, 0); }
        public void Die() { animator.SetBool(Action, true); animator.CrossFadeInFixedTime("Dead", .08f, 0, 0); }
        public void Resume() { animator.SetBool(Action, false); animator.CrossFadeInFixedTime("Locomotion", .09f, 0, 0); }
        public void DeathPose(bool dead)
        {
            visual.localRotation = Quaternion.Slerp(visual.localRotation, initialRotation * Quaternion.Euler(dead ? 78 : 0, 0, 0), Time.deltaTime * 5);
        }
        public void ResetPose()
        {
            visual.localRotation = initialRotation;
            animator.Rebind(); animator.Update(0); Resume();
        }
    }
}

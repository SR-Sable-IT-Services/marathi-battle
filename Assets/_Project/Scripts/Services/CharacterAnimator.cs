using GanimiKava.Content;
using UnityEngine;

namespace GanimiKava.Services
{
    /// <summary>Drives the shared Animator parameters. Does nothing until a controller is assigned.</summary>
    public sealed class CharacterAnimator : MonoBehaviour
    {
        public const string Speed = "Speed";
        public const string Crouch = "Crouch";
        public const string Dodge = "Dodge";

        private Animator animator;
        private AnimationTuning tuning;

        public void Init(Animator target, AnimationTuning animationTuning)
        {
            animator = target;
            tuning = animationTuning;
        }

        private bool Ready => animator != null && animator.runtimeAnimatorController != null;

        /// <param name="speedRatio">Movement speed divided by the unit's base speed.</param>
        public void Move(float speedRatio, bool crouching)
        {
            if (!Ready) return;
            animator.SetFloat(Speed, speedRatio, tuning.dampSeconds, Time.deltaTime);
            animator.SetBool(Crouch, crouching);
        }

        public void PlayDodge()
        {
            if (Ready) animator.SetTrigger(Dodge);
        }
    }
}

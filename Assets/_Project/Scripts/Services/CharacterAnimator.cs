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
        public const string Attack = "Attack";
        public const string ComboStep = "ComboStep";
        public const string Shoot = "Shoot";
        public const string Hit = "Hit";
        public const string Fallen = "Fallen";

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

        public void PlayDodge() => Trigger(Dodge);
        public void PlayShoot() => Trigger(Shoot);
        public void PlayHit() => Trigger(Hit);

        public void PlayAttack(int step)
        {
            if (!Ready) return;
            animator.SetInteger(ComboStep, step);
            animator.SetTrigger(Attack);
        }

        public void SetFallen(bool fallen)
        {
            if (Ready) animator.SetBool(Fallen, fallen);
            // Stand-ins have no animations, so lay them down.
            if (GetComponent<PlaceholderBody>() != null)
                transform.localRotation = Quaternion.Euler(fallen ? -90f : 0f, 0f, 0f);
        }

        private void Trigger(string name)
        {
            if (Ready) animator.SetTrigger(name);
        }
    }
}

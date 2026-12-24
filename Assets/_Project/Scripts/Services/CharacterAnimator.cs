using GanimiKava.Content;
using GanimiKava.Gameplay;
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
        private FigureBody figure;

        public void Init(Animator target, AnimationTuning animationTuning)
        {
            animator = target;
            tuning = animationTuning;
        }

        /// <summary>For code-built figures, which have no Animator.</summary>
        public void Init(FigureBody body) => figure = body;

        private bool Ready => animator != null && animator.runtimeAnimatorController != null;

        /// <param name="speedRatio">Movement speed divided by the unit's base speed.</param>
        public void Move(float speedRatio, bool crouching)
        {
            if (figure != null) figure.Crouching = crouching;
            if (!Ready) return;
            animator.SetFloat(Speed, speedRatio, tuning.dampSeconds, Time.deltaTime);
            animator.SetBool(Crouch, crouching);
        }

        public void PlayDodge()
        {
            Figure(FigureAction.Dodge);
            Trigger(Dodge);
        }

        public void PlayShoot()
        {
            Figure(FigureAction.Shoot);
            Trigger(Shoot);
        }

        public void PlayHit()
        {
            Figure(FigureAction.Hit);
            Trigger(Hit);
        }

        public void PlayAttack(int step)
        {
            Figure(FigureAction.Slash + Mathf.Clamp(step, 0, 3));
            if (!Ready) return;
            animator.SetInteger(ComboStep, step);
            animator.SetTrigger(Attack);
        }

        public void SetFallen(bool fallen)
        {
            if (figure != null) figure.Fallen = fallen;
            if (Ready) animator.SetBool(Fallen, fallen);
        }

        private void Figure(FigureAction action)
        {
            if (figure != null) figure.Play(action);
        }

        private void Trigger(string name)
        {
            if (Ready) animator.SetTrigger(name);
        }
    }
}

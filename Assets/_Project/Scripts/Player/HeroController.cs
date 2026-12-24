using GanimiKava.Combat;
using GanimiKava.Content;
using GanimiKava.Gameplay;
using GanimiKava.Services;
using UnityEngine;

namespace GanimiKava.Player
{
    /// <summary>Moves the hero body from the engine-free movement rules.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class HeroController : MonoBehaviour
    {
        private CharacterController body;
        private Transform visual, view;
        private PlayerTuning tuning;
        private PlayerInputState input;
        private CharacterAnimator animator;
        private float fallSpeed;
        private bool squash, wasDodging;

        public HeroMovement Movement { get; private set; }
        public Combatant Combatant;
        /// <summary>Set while swinging or aiming, so the stick does not turn the hero off the target.</summary>
        public bool FaceLocked;
        public bool Moving { get; private set; }
        public bool Sprinting { get; private set; }

        public void Init(PlayerTuning playerTuning, HeroMovement movement, PlayerInputState inputState,
            Transform heroVisual, Transform cameraPivot)
        {
            tuning = playerTuning;
            Movement = movement;
            input = inputState;
            visual = heroVisual;
            view = cameraPivot;
            body = GetComponent<CharacterController>();
            SetModel(heroVisual, null);
            SetHeight(tuning.standingHeight);
        }

        /// <summary>The model's pivot is at its feet.</summary>
        public void SetModel(Transform model, CharacterAnimator driver)
        {
            visual = model;
            animator = driver;
            squash = model.GetComponent<PlaceholderBody>() != null;
        }

        private void Update()
        {
            if (Combatant != null && !Combatant.Fighter.Alive) return;

            var move = Movement.Tick(Time.deltaTime, input);
            var yaw = Quaternion.Euler(0f, view.eulerAngles.y, 0f);
            var direction = yaw * new Vector3(move.DirectionX, 0f, move.DirectionY);
            if (move.Dodging && direction == Vector3.zero) direction = transform.forward;
            Moving = move.Speed > 0f;
            Sprinting = move.Sprinting;

            if (direction.sqrMagnitude > 0.001f && (!FaceLocked || move.Dodging))
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction),
                    tuning.turnDegreesPerSecond * Time.deltaTime);

            fallSpeed = body.isGrounded ? 2f : fallSpeed + tuning.gravity * Time.deltaTime;
            if (Combatant != null) body.Move(Combatant.Knockback);
            body.Move((direction.normalized * move.Speed + Vector3.down * fallSpeed) * Time.deltaTime);

            SetHeight(Movement.Crouching ? tuning.crouchingHeight : tuning.standingHeight);

            if (animator != null)
            {
                if (move.Dodging && !wasDodging) animator.PlayDodge();
                animator.Move(move.Speed / Movement.BaseSpeed, Movement.Crouching);
            }
            wasDodging = move.Dodging;
        }

        private void SetHeight(float height)
        {
            body.radius = tuning.bodyRadius;
            body.height = height;
            body.center = new Vector3(0f, height / 2f, 0f);
            // Real models crouch through their animation.
            if (squash) visual.localScale = new Vector3(1f, height / tuning.standingHeight, 1f);
        }
    }
}

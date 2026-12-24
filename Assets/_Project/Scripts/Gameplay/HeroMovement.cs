using System;
using GanimiKava.Content;

namespace GanimiKava.Gameplay
{
    public struct MoveResult
    {
        /// <summary>Camera-relative direction. Zero while dodging with no input means "straight ahead".</summary>
        public float DirectionX, DirectionY;
        /// <summary>Metres per second.</summary>
        public float Speed;
        public bool Sprinting, Dodging;
    }

    /// <summary>Stance, sprint, dodge and stamina rules, without any engine types.</summary>
    public sealed class HeroMovement
    {
        private readonly PlayerTuning tuning;
        private readonly float baseSpeed;
        private float dodgeLeft, cooldownLeft, dodgeX, dodgeY;
        private bool exhausted;

        public float BaseSpeed => baseSpeed;
        public Stamina Stamina { get; }
        public bool Crouching { get; private set; }
        public bool IsDodging => dodgeLeft > 0f;
        /// <summary>Set by combat: slows the hero while swinging, zero while stunned. Dodging ignores it.</summary>
        public float SpeedScale = 1f;

        public HeroMovement(PlayerTuning tuning, UnitStats stats, float conditionSpeedMultiplier = 1f)
        {
            this.tuning = tuning;
            baseSpeed = stats.speed * conditionSpeedMultiplier;
            Stamina = new Stamina(stats.stamina, tuning.staminaRegenPerSecond, tuning.staminaRegenDelaySeconds);
        }

        public MoveResult Tick(float deltaTime, PlayerInputState input)
        {
            var x = input.MoveX;
            var y = input.MoveY;
            var length = (float)Math.Sqrt(x * x + y * y);
            if (length > 1f)
            {
                x /= length;
                y /= length;
                length = 1f;
            }

            cooldownLeft = Math.Max(0f, cooldownLeft - deltaTime);
            if (input.CrouchPressed) Crouching = !Crouching;

            if (input.DodgePressed && dodgeLeft <= 0f && cooldownLeft <= 0f && Stamina.TrySpend(tuning.dodgeStaminaCost))
            {
                dodgeLeft = tuning.dodgeSeconds;
                dodgeX = length > 0f ? x / length : 0f;
                dodgeY = length > 0f ? y / length : 0f;
                Crouching = false;
            }

            if (dodgeLeft > 0f)
            {
                // Scale the last step so the dodge always covers the same distance.
                var step = Math.Min(deltaTime, dodgeLeft);
                dodgeLeft -= deltaTime;
                if (dodgeLeft <= 0f) cooldownLeft = tuning.dodgeCooldownSeconds;
                Stamina.Tick(deltaTime);
                var speed = deltaTime > 0f ? tuning.dodgeDistance / tuning.dodgeSeconds * step / deltaTime : 0f;
                return new MoveResult { DirectionX = dodgeX, DirectionY = dodgeY, Speed = speed, Dodging = true };
            }

            // After running dry, sprint stays off until some stamina is back, so it does not flicker.
            if (Stamina.Current <= 0f) exhausted = true;
            else if (Stamina.Current >= tuning.minStaminaToSprint) exhausted = false;

            var sprinting = input.Sprint && length > 0f && !exhausted && Stamina.Current > 0f;
            if (sprinting)
            {
                Crouching = false;
                Stamina.Drain(tuning.sprintStaminaPerSecond * deltaTime);
            }
            Stamina.Tick(deltaTime);

            var multiplier = sprinting ? tuning.sprintMultiplier : Crouching ? tuning.crouchMultiplier : 1f;
            return new MoveResult
            {
                DirectionX = x, DirectionY = y,
                Speed = length > 0f ? baseSpeed * multiplier * length * SpeedScale : 0f,
                Sprinting = sprinting
            };
        }
    }
}

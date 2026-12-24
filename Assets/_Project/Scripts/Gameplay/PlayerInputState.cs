namespace GanimiKava.Gameplay
{
    /// <summary>Written by touch UI and keyboard, read by the hero and camera.</summary>
    public sealed class PlayerInputState
    {
        public float TouchX, TouchY, KeyX, KeyY;
        public bool TouchSprint, KeySprint;
        public bool CrouchPressed, DodgePressed, AttackPressed, SpecialPressed;
        /// <summary>Held while aiming; the shot goes on release.</summary>
        public bool Aiming, ShootReleased;
        public bool HornPressed, TrapPressed, SquadPressed;
        public SquadOrder? Order;
        /// <summary>Drag since last frame, in screen units.</summary>
        public float LookX, LookY;

        public float MoveX => TouchX != 0f || TouchY != 0f ? TouchX : KeyX;
        public float MoveY => TouchX != 0f || TouchY != 0f ? TouchY : KeyY;
        public bool Sprint => TouchSprint || KeySprint;

        /// <summary>Call once at the end of each frame.</summary>
        public void ClearFrame()
        {
            CrouchPressed = DodgePressed = AttackPressed = SpecialPressed = ShootReleased = HornPressed = TrapPressed = SquadPressed = false;
            Order = null;
            LookX = LookY = 0f;
        }
    }
}

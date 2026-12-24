using System;
using GanimiKava.Content;

namespace GanimiKava.Gameplay
{
    public enum FigureAction { None, Slash, Backslash, Thrust, Overhead, Shoot, Hit, Dodge }

    /// <summary>Joint angles in degrees. Limbs: positive swings forward. Lean: positive tips forward.</summary>
    public struct FigurePose
    {
        public float LeftLeg, RightLeg, LeftArm, RightArm;
        /// <summary>The weapon arm moved across the body.</summary>
        public float RightArmSide;
        public float Lean, Twist, Roll, Fall;
        /// <summary>Metres the hips sink.</summary>
        public float Drop;

        /// <param name="phase">Walk cycle in turns.</param>
        /// <param name="moving">0 standing still, 1 at full stride or more.</param>
        /// <param name="crouch">0..1 blend.</param>
        /// <param name="progress">0..1 through the action.</param>
        /// <param name="fallen">0..1 blend.</param>
        public static FigurePose At(FigureTuning tuning, float phase, float moving, float crouch,
            FigureAction action, float progress, float fallen)
        {
            var pose = new FigurePose();
            moving = Math.Min(1.3f, Math.Max(0f, moving));
            var step = (float)Math.Sin(phase * 2.0 * Math.PI) * moving;

            pose.LeftLeg = step * tuning.legSwingDegrees;
            pose.RightLeg = -pose.LeftLeg;
            pose.LeftArm = -step * tuning.armSwingDegrees;
            // The weapon is held a little forward.
            pose.RightArm = 20f + step * tuning.armSwingDegrees * 0.5f;
            pose.Lean = moving * 6f + crouch * 30f;
            pose.Drop = crouch * tuning.crouchDrop;

            var t = Math.Min(1f, Math.Max(0f, progress));
            // Out and back: 0 at both ends, 1 in the middle.
            var arc = (float)Math.Sin(t * Math.PI);
            // Wind up for the first third, then strike through.
            var strike = t < 0.35f ? -t / 0.35f : Math.Min(1f, -1f + (t - 0.35f) / 0.3f * 2f);
            var settle = t > 0.75f ? (1f - t) / 0.25f : 1f;

            switch (action)
            {
                case FigureAction.Slash:
                case FigureAction.Backslash:
                    var side = action == FigureAction.Slash ? 1f : -1f;
                    pose.RightArm = 80f;
                    pose.RightArmSide = -side * strike * 90f * settle;
                    pose.Twist = side * strike * 35f * settle;
                    break;
                case FigureAction.Thrust:
                    pose.RightArm = 60f + strike * 35f * settle;
                    pose.Lean += Math.Max(0f, strike) * 18f * settle;
                    break;
                case FigureAction.Overhead:
                    pose.RightArm = 110f - strike * 70f * settle;
                    pose.Lean += strike * 22f * settle;
                    break;
                case FigureAction.Shoot:
                    var raised = Math.Min(1f, arc * 2f);
                    pose.LeftArm = 90f * raised;
                    pose.RightArm = 20f + 70f * raised;
                    pose.RightArmSide = -30f * raised;
                    pose.Twist = -25f * raised;
                    break;
                case FigureAction.Hit:
                    pose.Lean -= 25f * arc;
                    break;
                case FigureAction.Dodge:
                    pose.Roll = 360f * t;
                    pose.Drop = Math.Max(pose.Drop, 0.45f * arc);
                    break;
            }

            pose.Fall = 90f * Math.Min(1f, Math.Max(0f, fallen));
            return pose;
        }
    }
}

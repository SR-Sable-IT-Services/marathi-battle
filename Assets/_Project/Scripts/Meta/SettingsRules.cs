using System;
using System.Collections.Generic;
using GanimiKava.Content;

namespace GanimiKava.Meta
{
    /// <summary>How each setting changes when tapped, and where a dragged control ends up.</summary>
    public static class SettingsRules
    {
        /// <summary>One step up, wrapping round to the minimum after the maximum.</summary>
        public static float Step(float value, float min, float max, float step)
        {
            var next = (float)Math.Round(value + step, 2);
            return next > max + 0.001f ? min : Math.Max(min, next);
        }

        public static T Next<T>(IReadOnlyList<T> options, T current)
        {
            for (var i = 0; i < options.Count; i++)
                if (Equals(options[i], current)) return options[(i + 1) % options.Count];
            return options[0];
        }

        /// <summary>The player's placement of a control, or the default one.</summary>
        public static ControlPlacement Placement(Settings settings, ControlButton control) =>
            settings.controlLayout.TryGetValue(control.id, out var saved)
                ? saved
                : new ControlPlacement { x = control.x, y = control.y };

        /// <param name="right">Drag to the right, in layout units.</param>
        /// <param name="down">Drag downwards.</param>
        public static void Drag(Settings settings, ControlButton control, float right, float down, float screenWidth, float screenHeight)
        {
            var p = Placement(settings, control);
            var size = control.size * p.scale;
            // Stored distances are measured from the button's own corner.
            var x = p.x + (control.corner == ScreenCorner.BottomRight ? -right : right);
            var y = p.y + (control.corner == ScreenCorner.TopCentre ? down : -down);

            var maxX = control.corner == ScreenCorner.TopCentre ? (screenWidth - size) / 2f : screenWidth - size;
            var minX = control.corner == ScreenCorner.TopCentre ? -maxX : 0f;
            p.x = Clamp(x, minX, maxX);
            p.y = Clamp(y, 0f, screenHeight - size);
            settings.controlLayout[control.id] = p;
        }

        public static void Resize(Settings settings, ControlButton control, float change, OptionsTuning options)
        {
            var p = Placement(settings, control);
            p.scale = Clamp((float)Math.Round(p.scale + change, 2), options.controlScaleMin, options.controlScaleMax);
            settings.controlLayout[control.id] = p;
        }

        private static float Clamp(float value, float min, float max) => Math.Max(min, Math.Min(max, value));
    }
}

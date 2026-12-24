using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace GanimiKava.UI
{
    /// <summary>Scout, plan and result screens, the plan's spot buttons and the objective line.
    /// Shows the text it is given; the level runner does the wording.</summary>
    public sealed class FlowScreens
    {
        private static readonly Color Panel = new Color(0.08f, 0.06f, 0.05f, 0.88f);
        private static readonly Color Accent = new Color(1f, 0.55f, 0.1f, 0.95f);

        private readonly VisualElement screen;
        private readonly Label objective;
        private readonly Dictionary<string, (VisualElement box, Label label)> spots =
            new Dictionary<string, (VisualElement, Label)>();

        /// <summary>Drag distance in pixels on the scout and plan screens.</summary>
        public Action<Vector2> Dragged;

        public FlowScreens(VisualElement root)
        {
            screen = Full();
            root.Add(screen);

            var line = new VisualElement { pickingMode = PickingMode.Ignore };
            line.style.position = Position.Absolute;
            line.style.left = line.style.right = 0;
            line.style.top = 190;
            line.style.alignItems = Align.Center;
            root.Add(line);
            objective = GameUI.Label(line, 34);
        }

        public void Objective(string text) => objective.text = text;

        public void Clear()
        {
            screen.Clear();
            spots.Clear();
        }

        /// <summary>A side panel of text with one action button, over a draggable view.</summary>
        public void ShowBriefing(string title, IEnumerable<string> lines, string action, Action pressed, string pause, Action pausePressed)
        {
            Clear();
            DragArea();

            var panel = new VisualElement();
            panel.style.position = Position.Absolute;
            panel.style.left = 40;
            panel.style.top = 260;
            panel.style.width = 560;
            panel.style.backgroundColor = Panel;
            panel.style.paddingLeft = panel.style.paddingRight = panel.style.paddingTop = panel.style.paddingBottom = 24;
            screen.Add(panel);

            Line(panel, title, 48, Accent);
            foreach (var text in lines) Line(panel, text, 30, Color.white);

            Button(screen, action, 420, pressed, bottom: 40, right: 60);
            Button(screen, pause, 240, pausePressed, top: 40, right: 60);
        }

        /// <summary>Adds or relabels a tappable marker; place it each frame with <see cref="MoveSpot"/>.</summary>
        public void Spot(string id, string text, bool filled, Action pressed)
        {
            if (!spots.TryGetValue(id, out var spot))
            {
                var box = GameUI.Box(screen, 250, 120, 16, Panel);
                box.style.position = Position.Absolute;
                box.RegisterCallback<PointerDownEvent>(_ => pressed());
                spot = (box, GameUI.Label(box, 26));
                spot.label.style.unityTextAlign = TextAnchor.MiddleCenter;
                spot.label.style.whiteSpace = WhiteSpace.Normal;
                spots[id] = spot;
            }
            spot.label.text = text;
            spot.box.style.backgroundColor = filled ? Accent : Panel;
        }

        public void MoveSpot(string id, Vector2 panelPosition)
        {
            if (!spots.TryGetValue(id, out var spot)) return;
            spot.box.style.left = panelPosition.x - 125f;
            spot.box.style.top = panelPosition.y - 60f;
        }

        public void ShowResult(string title, IEnumerable<string> lines, string retry, Action pressed, string map, Action mapPressed)
        {
            Clear();
            var back = Full();
            back.style.backgroundColor = Panel;
            back.style.alignItems = Align.Center;
            back.style.justifyContent = Justify.Center;
            screen.Add(back);

            Line(back, title, 80, Accent);
            foreach (var text in lines) Line(back, text, 36, Color.white);
            Button(back, retry, 360, pressed).style.marginTop = 30;
            Button(back, map, 360, mapPressed).style.marginTop = 20;
        }

        private static VisualElement Full()
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.style.position = Position.Absolute;
            element.style.left = element.style.right = element.style.top = element.style.bottom = 0;
            return element;
        }

        private void DragArea()
        {
            var area = Full();
            area.pickingMode = PickingMode.Position;
            screen.Add(area);
            area.RegisterCallback<PointerDownEvent>(e => area.CapturePointer(e.pointerId));
            area.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (area.HasPointerCapture(e.pointerId)) Dragged?.Invoke(e.deltaPosition);
            });
            area.RegisterCallback<PointerUpEvent>(e => area.ReleasePointer(e.pointerId));
        }

        private static void Line(VisualElement parent, string text, int size, Color color)
        {
            var label = GameUI.Label(parent, size);
            label.style.color = color;
            label.style.whiteSpace = WhiteSpace.Normal;
            label.text = text;
        }

        private static VisualElement Button(VisualElement parent, string text, float width, Action pressed,
            float? top = null, float? bottom = null, float? right = null)
        {
            var box = GameUI.Box(parent, width, 100, 20, Accent);
            if (right.HasValue)
            {
                box.style.position = Position.Absolute;
                box.style.right = right.Value;
                if (top.HasValue) box.style.top = top.Value;
                if (bottom.HasValue) box.style.bottom = bottom.Value;
            }
            box.RegisterCallback<PointerDownEvent>(_ => pressed());
            GameUI.Label(box, 36).text = text;
            return box;
        }
    }
}

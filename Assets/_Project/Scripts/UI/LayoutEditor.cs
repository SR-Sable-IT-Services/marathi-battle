using System;
using GanimiKava.Content;
using GanimiKava.Meta;
using UnityEngine;
using UnityEngine.UIElements;

namespace GanimiKava.UI
{
    /// <summary>Drag the touch controls where they suit the player.</summary>
    public sealed class LayoutEditor
    {
        private static readonly Color Idle = new Color(1f, 1f, 1f, 0.2f);
        private static readonly Color Chosen = new Color(1f, 0.55f, 0.1f, 0.8f);

        private readonly VisualElement screen, controls;
        private readonly ContentRegistry content;
        private readonly Settings settings;
        private readonly string language;
        private ControlButton selected;

        public LayoutEditor(VisualElement root, ContentRegistry content, Settings settings, Action done)
        {
            this.content = content;
            this.settings = settings;
            language = settings.language;

            screen = Full();
            screen.style.backgroundColor = new Color(0.09f, 0.07f, 0.05f, 0.98f);
            root.Add(screen);
            controls = Full();
            controls.pickingMode = PickingMode.Ignore;
            screen.Add(controls);

            // In the middle, clear of where controls usually sit.
            var tools = new VisualElement();
            tools.style.position = Position.Absolute;
            tools.style.left = tools.style.right = 0;
            tools.style.top = 380;
            tools.style.alignItems = Align.Center;
            screen.Add(tools);
            GameUI.Label(tools, 34).text = content.Text("layout.hint", language);

            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            tools.Add(row);
            Tool(row, "layout.smaller", () => Resize(-content.Options.controlScaleStep));
            Tool(row, "layout.bigger", () => Resize(content.Options.controlScaleStep));
            Tool(row, "layout.reset", () =>
            {
                settings.controlLayout.Clear();
                Draw();
            });
            Tool(row, "layout.done", () =>
            {
                screen.RemoveFromHierarchy();
                done();
            });
            Draw();
        }

        private void Resize(float change)
        {
            if (selected == null) return;
            SettingsRules.Resize(settings, selected, change, content.Options);
            Draw();
        }

        private void Draw()
        {
            controls.Clear();
            foreach (var control in content.Controls.Values) DrawControl(control);
        }

        private void DrawControl(ControlButton control)
        {
            var placement = SettingsRules.Placement(settings, control);
            var size = control.size * placement.scale;
            var box = GameUI.Box(controls, size, size, size / 2f, control == selected ? Chosen : Idle);
            GameUI.Place(box, control.corner, placement.x, placement.y);
            // The joystick has no caption in play, so borrow one here.
            var label = GameUI.Label(box, 28);
            label.text = content.Text(control.textKey, language);

            box.RegisterCallback<PointerDownEvent>(e =>
            {
                box.CapturePointer(e.pointerId);
                selected = control;
                foreach (var other in controls.Children()) other.style.backgroundColor = Idle;
                box.style.backgroundColor = Chosen;
            });
            box.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (!box.HasPointerCapture(e.pointerId)) return;
                SettingsRules.Drag(settings, control, e.deltaPosition.x, e.deltaPosition.y,
                    screen.resolvedStyle.width, screen.resolvedStyle.height);
                var moved = SettingsRules.Placement(settings, control);
                GameUI.Place(box, control.corner, moved.x, moved.y);
            });
            box.RegisterCallback<PointerUpEvent>(e => box.ReleasePointer(e.pointerId));
        }

        private void Tool(VisualElement row, string key, Action pressed)
        {
            var box = GameUI.Box(row, 260, 90, 18, new Color(0.25f, 0.18f, 0.12f, 1f));
            box.style.marginLeft = box.style.marginRight = 8;
            box.style.marginTop = 16;
            box.RegisterCallback<ClickEvent>(_ => pressed());
            GameUI.Label(box, 32).text = content.Text(key, language);
        }

        private static VisualElement Full()
        {
            var element = new VisualElement();
            element.style.position = Position.Absolute;
            element.style.left = element.style.right = element.style.top = element.style.bottom = 0;
            return element;
        }
    }
}

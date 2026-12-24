using System;
using System.Collections.Generic;
using GanimiKava.Content;
using GanimiKava.Gameplay;
using GanimiKava.Meta;
using UnityEngine;
using UnityEngine.UIElements;

namespace GanimiKava.UI
{
    /// <summary>Joystick, buttons and the drag-to-look area, laid out from controls data and the saved layout.</summary>
    public sealed class TouchControls
    {
        private static readonly Color Idle = new Color(0f, 0f, 0f, 0.4f);

        private readonly PlayerInputState input;
        private readonly Dictionary<ControlAction, (Label label, string key, VisualElement box)> labels =
            new Dictionary<ControlAction, (Label, string, VisualElement)>();
        private ContentRegistry content;
        private string language;

        public TouchControls(VisualElement root, ContentRegistry content, Settings settings, PlayerInputState input)
        {
            this.input = input;
            this.content = content;
            LookArea(root);

            foreach (var control in content.Controls.Values)
            {
                var x = control.x;
                var y = control.y;
                var size = control.size;
                if (settings.controlLayout.TryGetValue(control.id, out var saved))
                {
                    x = saved.x;
                    y = saved.y;
                    size *= saved.scale;
                }

                var box = GameUI.Box(root, size, size, size / 2f, Idle);
                GameUI.Place(box, control.corner, x, y);

                if (control.action == ControlAction.Move) Joystick(box, size, content.Player.joystickDeadZone);
                else
                {
                    labels[control.action] = (GameUI.Label(box, 34), control.textKey, box);
                    switch (control.action)
                    {
                        case ControlAction.Sprint: Press(box, () => input.TouchSprint = true, () => input.TouchSprint = false); break;
                        case ControlAction.Crouch: Press(box, () => input.CrouchPressed = true, null); break;
                        case ControlAction.Dodge: Press(box, () => input.DodgePressed = true, null); break;
                        case ControlAction.Attack: Press(box, () => input.AttackPressed = true, null); break;
                        case ControlAction.Special: Press(box, () => input.SpecialPressed = true, null); break;
                        case ControlAction.Shoot: ShootButton(box); break;
                        case ControlAction.Horn: Press(box, () => input.HornPressed = true, null); break;
                        case ControlAction.Trap: Press(box, () => input.TrapPressed = true, null); break;
                        case ControlAction.OrderSquad: Press(box, () => input.SquadPressed = true, null); break;
                        case ControlAction.OrderHold: Press(box, () => input.Order = SquadOrder.Hold, null); break;
                        case ControlAction.OrderAttack: Press(box, () => input.Order = SquadOrder.Attack, null); break;
                        case ControlAction.OrderFlank: Press(box, () => input.Order = SquadOrder.Flank, null); break;
                        case ControlAction.OrderRetreat: Press(box, () => input.Order = SquadOrder.Retreat, null); break;
                    }
                }
            }
        }

        public void Refresh(string newLanguage)
        {
            language = newLanguage;
            foreach (var entry in labels.Values) entry.label.text = content.Text(entry.key, language);
        }

        /// <summary>Adds a count or timer under a button's name.</summary>
        public void Note(ControlAction action, string note)
        {
            if (!labels.TryGetValue(action, out var entry)) return;
            var name = content.Text(entry.key, language);
            entry.label.text = string.IsNullOrEmpty(note) ? name : $"{name}\n{note}";
        }

        /// <summary>Replaces a button's text; null restores its name.</summary>
        public void Rename(ControlAction action, string text)
        {
            if (labels.TryGetValue(action, out var entry)) entry.label.text = text ?? content.Text(entry.key, language);
        }

        public void Hide(ControlAction action)
        {
            if (labels.TryGetValue(action, out var entry)) entry.box.style.display = DisplayStyle.None;
        }

        // Hold to aim, drag to adjust, lift to loose.
        private void ShootButton(VisualElement box)
        {
            var released = false;
            Press(box, () => input.Aiming = true, () =>
            {
                input.Aiming = false;
                if (released) input.ShootReleased = true;
                released = false;
            });
            box.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (!box.HasPointerCapture(e.pointerId)) return;
                input.LookX += e.deltaPosition.x;
                input.LookY += e.deltaPosition.y;
            });
            // Registered before the capture is dropped, so a lifted finger fires and a cancelled touch does not.
            box.RegisterCallback<PointerUpEvent>(_ => released = true, TrickleDown.TrickleDown);
        }

        private void LookArea(VisualElement root)
        {
            var area = new VisualElement();
            area.style.position = Position.Absolute;
            area.style.left = area.style.right = area.style.top = area.style.bottom = 0;
            root.Add(area);

            area.RegisterCallback<PointerDownEvent>(e => area.CapturePointer(e.pointerId));
            area.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (!area.HasPointerCapture(e.pointerId)) return;
                input.LookX += e.deltaPosition.x;
                input.LookY += e.deltaPosition.y;
            });
            area.RegisterCallback<PointerUpEvent>(e => area.ReleasePointer(e.pointerId));
        }

        private static void Press(VisualElement box, Action down, Action up)
        {
            box.RegisterCallback<PointerDownEvent>(e =>
            {
                box.CapturePointer(e.pointerId);
                box.style.backgroundColor = new Color(1f, 0.55f, 0.1f, 0.7f);
                down();
            });

            void Release()
            {
                box.style.backgroundColor = Idle;
                up?.Invoke();
            }

            box.RegisterCallback<PointerUpEvent>(e => box.ReleasePointer(e.pointerId));
            box.RegisterCallback<PointerCaptureOutEvent>(_ => Release());
        }

        private void Joystick(VisualElement pad, float size, float deadZone)
        {
            var knob = GameUI.Box(pad, size * 0.4f, size * 0.4f, size * 0.2f, new Color(1f, 1f, 1f, 0.6f));
            knob.pickingMode = PickingMode.Ignore;

            void Move(Vector2 local)
            {
                var half = size / 2f;
                var stick = Vector2.ClampMagnitude((local - new Vector2(half, half)) / half, 1f);
                knob.style.translate = new Translate(stick.x * half * 0.6f, stick.y * half * 0.6f);
                if (stick.magnitude < deadZone) stick = Vector2.zero;
                input.TouchX = stick.x;
                input.TouchY = -stick.y; // UI y points down
            }

            pad.RegisterCallback<PointerDownEvent>(e =>
            {
                pad.CapturePointer(e.pointerId);
                Move(e.localPosition);
            });
            pad.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (pad.HasPointerCapture(e.pointerId)) Move(e.localPosition);
            });
            pad.RegisterCallback<PointerUpEvent>(e => pad.ReleasePointer(e.pointerId));
            pad.RegisterCallback<PointerCaptureOutEvent>(_ =>
            {
                knob.style.translate = new Translate(0f, 0f);
                input.TouchX = input.TouchY = 0f;
            });
        }
    }
}

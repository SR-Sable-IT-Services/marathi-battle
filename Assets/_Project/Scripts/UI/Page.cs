using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace GanimiKava.UI
{
    /// <summary>A full-screen menu page: title, optional back button and a scrolling body of text and buttons.
    /// Used for every menu, the story card, settings and pause.</summary>
    public sealed class Page
    {
        private static readonly Color Back = new Color(0.09f, 0.07f, 0.05f, 0.97f);
        private static readonly Color Idle = new Color(0.25f, 0.18f, 0.12f, 1f);
        public static readonly Color Accent = new Color(1f, 0.55f, 0.1f, 1f);

        /// <summary>Raised when any menu button is chosen, for the tap sound.</summary>
        public static Action Clicked;

        private readonly VisualElement screen;
        public VisualElement Body { get; }

        public Page(VisualElement root, string title, string back = null, Action backPressed = null)
        {
            screen = new VisualElement();
            screen.style.position = Position.Absolute;
            screen.style.left = screen.style.right = screen.style.top = screen.style.bottom = 0;
            screen.style.backgroundColor = Back;
            screen.style.alignItems = Align.Center;
            screen.style.paddingTop = 40;
            root.Add(screen);

            var heading = GameUI.Label(screen, 70);
            heading.style.color = Accent;
            heading.style.marginBottom = 20;
            heading.text = title;

            var scroll = new ScrollView();
            scroll.style.alignSelf = Align.Stretch;
            scroll.style.flexGrow = 1;
            scroll.contentContainer.style.alignItems = Align.Center;
            screen.Add(scroll);
            Body = scroll.contentContainer;

            if (back == null) return;
            var button = Button(screen, back, backPressed, 240);
            button.style.position = Position.Absolute;
            button.style.left = 60;
            button.style.top = 40;
        }

        public void Close() => screen.RemoveFromHierarchy();

        public Label Text(string text, float size = 34, VisualElement parent = null)
        {
            var label = GameUI.Label(parent ?? Body, size);
            label.text = text;
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.maxWidth = 1200;
            label.style.marginBottom = 16;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            return label;
        }

        /// <summary>A horizontal group, for difficulty choices and chapter columns.</summary>
        public VisualElement Row()
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.justifyContent = Justify.Center;
            Body.Add(row);
            return row;
        }

        public VisualElement Add(string text, Action pressed, float width = 620, bool enabled = true,
            bool selected = false, VisualElement parent = null)
        {
            var button = Button(parent ?? Body, text, enabled ? pressed : null, width);
            button.style.marginBottom = 16;
            button.style.marginLeft = button.style.marginRight = 8;
            if (selected) button.style.backgroundColor = Accent;
            if (!enabled) button.style.opacity = 0.4f;
            return button;
        }

        private static VisualElement Button(VisualElement parent, string text, Action pressed, float width)
        {
            var box = GameUI.Box(parent, width, 90, 18, Idle);
            box.style.flexShrink = 0;
            // A click rather than a press, so dragging the list does not choose things.
            if (pressed != null) box.RegisterCallback<ClickEvent>(_ =>
            {
                Clicked?.Invoke();
                pressed();
            });
            var label = GameUI.Label(box, 34);
            label.text = text;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            return box;
        }
    }
}

using GanimiKava.Content;
using UnityEngine;
using UnityEngine.UIElements;

namespace GanimiKava.UI
{
    public static class TextTest
    {
        private const int Samples = 5;

        /// <summary>Shows the same words with both text engines, to see which one joins Devanagari correctly.</summary>
        public static VisualElement Build(VisualElement root, ContentRegistry content)
        {
            var screen = new VisualElement();
            screen.style.position = Position.Absolute;
            screen.style.left = screen.style.right = screen.style.top = screen.style.bottom = 0;
            screen.style.backgroundColor = new Color(0.08f, 0.06f, 0.05f, 0.98f);
            screen.style.flexDirection = FlexDirection.Row;
            screen.style.justifyContent = Justify.SpaceAround;
            screen.style.paddingTop = 80;
            root.Add(screen);

            foreach (var advanced in new[] { false, true })
            {
                var column = new VisualElement();
                screen.Add(column);
                var title = GameUI.Label(column, 44);
                title.text = content.Text(advanced ? "test.advanced" : "test.standard");
                title.style.color = new Color(1f, 0.65f, 0.1f);
                TextGeneratorChoice.Apply(title, advanced);
                for (var i = 1; i <= Samples; i++)
                {
                    var sample = GameUI.Label(column, 48);
                    sample.text = content.Text($"test.sample_{i}");
                    sample.style.marginTop = 30;
                    TextGeneratorChoice.Apply(sample, advanced);
                }
            }

            var close = GameUI.Box(screen, 220, 80, 16, new Color(1f, 1f, 1f, 0.2f));
            close.style.position = Position.Absolute;
            close.style.bottom = 40;
            close.RegisterCallback<PointerDownEvent>(_ => screen.RemoveFromHierarchy());
            GameUI.Label(close, 32).text = content.Text("test.close");
            return screen;
        }
    }
}

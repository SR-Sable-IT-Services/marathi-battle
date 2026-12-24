using GanimiKava.Content;
using UnityEngine;
using UnityEngine.UIElements;

namespace GanimiKava.UI
{
    /// <summary>Stamina bar, hidden indicator, language button and the Marathi rendering test.</summary>
    public sealed class Hud
    {
        private const int Samples = 5;

        private readonly VisualElement fill, test;
        private readonly Label stamina, hidden, language, open;
        private ContentRegistry content;
        private string currentLanguage;

        public Hud(VisualElement root, ContentRegistry content, System.Action toggleLanguage)
        {
            this.content = content;

            var panel = new VisualElement { pickingMode = PickingMode.Ignore };
            panel.style.position = Position.Absolute;
            panel.style.left = 60;
            panel.style.top = 40;
            root.Add(panel);

            stamina = GameUI.Label(panel, 30);
            var bar = GameUI.Box(panel, 420, 18, 9, new Color(0f, 0f, 0f, 0.5f));
            bar.style.alignItems = Align.FlexStart;
            fill = GameUI.Box(bar, 420, 18, 9, new Color(1f, 0.65f, 0.1f));
            hidden = GameUI.Label(panel, 36);

            language = TopButton(root, 60, toggleLanguage);
            open = TopButton(root, 320, () => test.style.display = DisplayStyle.Flex);
            test = BuildTest(root);
        }

        public void Refresh(string newLanguage)
        {
            currentLanguage = newLanguage;
            language.text = content.Text("hud.language", newLanguage);
            open.text = content.Text("test.open", newLanguage);
            stamina.text = content.Text("hud.stamina", newLanguage);
        }

        public void Show(float staminaFraction, float concealment)
        {
            fill.style.width = 420f * Mathf.Clamp01(staminaFraction);
            hidden.text = concealment > 0f
                ? $"{content.Text("hud.hidden", currentLanguage)} {Mathf.RoundToInt(concealment * 100f)}%"
                : content.Text("hud.exposed", currentLanguage);
            hidden.style.color = concealment > 0f ? new Color(0.5f, 1f, 0.5f) : Color.white;
        }

        private static Label TopButton(VisualElement root, float right, System.Action clicked)
        {
            var box = GameUI.Box(root, 240, 80, 16, new Color(0f, 0f, 0f, 0.5f));
            box.style.position = Position.Absolute;
            box.style.top = 40;
            box.style.right = right;
            box.RegisterCallback<PointerDownEvent>(_ => clicked());
            return GameUI.Label(box, 30);
        }

        // Shows the same words with both text engines, to see which one joins Devanagari correctly.
        private VisualElement BuildTest(VisualElement root)
        {
            var screen = new VisualElement();
            screen.style.position = Position.Absolute;
            screen.style.left = screen.style.right = screen.style.top = screen.style.bottom = 0;
            screen.style.backgroundColor = new Color(0.08f, 0.06f, 0.05f, 0.98f);
            screen.style.flexDirection = FlexDirection.Row;
            screen.style.justifyContent = Justify.SpaceAround;
            screen.style.paddingTop = 80;
            screen.style.display = DisplayStyle.None;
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
            close.RegisterCallback<PointerDownEvent>(_ => screen.style.display = DisplayStyle.None);
            GameUI.Label(close, 32).text = content.Text("test.close");
            return screen;
        }
    }
}

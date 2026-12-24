using GanimiKava.Content;
using UnityEngine;
using UnityEngine.UIElements;

namespace GanimiKava.UI
{
    /// <summary>One UI Toolkit panel built from code, with the bundled Devanagari font.</summary>
    public static class GameUI
    {
        public const int ReferenceWidth = 1920;
        public const int ReferenceHeight = 1080;

        public static VisualElement CreateRoot(GameObject host)
        {
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("UI/GameTheme");
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(ReferenceWidth, ReferenceHeight);
            settings.match = 1f;

            var document = host.AddComponent<UIDocument>();
            document.panelSettings = settings;

            var root = document.rootVisualElement;
            root.style.flexGrow = 1;
            var font = Resources.Load<Font>("Fonts/NotoSansDevanagari-Regular");
            if (font != null) root.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromFont(font));
            else Debug.LogError("Devanagari font missing from UI/Resources/Fonts.");
            return root;
        }

        public static Label Label(VisualElement parent, float size)
        {
            var label = new Label { pickingMode = PickingMode.Ignore };
            label.style.fontSize = size;
            label.style.color = Color.white;
            parent.Add(label);
            return label;
        }

        /// <summary>A plain touchable box. Button is avoided because it swallows pointer events.</summary>
        public static VisualElement Box(VisualElement parent, float width, float height, float radius, Color color)
        {
            var box = new VisualElement();
            var s = box.style;
            s.width = width;
            s.height = height;
            s.backgroundColor = color;
            s.alignItems = Align.Center;
            s.justifyContent = Justify.Center;
            s.borderTopLeftRadius = s.borderTopRightRadius = s.borderBottomLeftRadius = s.borderBottomRightRadius = radius;
            parent.Add(box);
            return box;
        }

        public static void Place(VisualElement element, ScreenCorner corner, float x, float y)
        {
            element.style.position = Position.Absolute;
            if (corner == ScreenCorner.TopCentre)
            {
                element.style.top = y;
                element.style.left = Length.Percent(50);
                var half = element.style.width.value.value / 2f;
                element.style.marginLeft = x - half;
                return;
            }
            element.style.bottom = y;
            if (corner == ScreenCorner.BottomLeft) element.style.left = x;
            else element.style.right = x;
        }
    }
}

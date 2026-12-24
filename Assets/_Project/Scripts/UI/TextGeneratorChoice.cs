using UnityEngine;
using UnityEngine.UIElements;

namespace GanimiKava.UI
{
    // Kept apart because this API only exists in Unity 6.
    internal static class TextGeneratorChoice
    {
        public static void Apply(VisualElement element, bool advanced) =>
            element.style.unityTextGenerator = new StyleEnum<TextGeneratorType>(
                advanced ? TextGeneratorType.Advanced : TextGeneratorType.Standard);
    }
}

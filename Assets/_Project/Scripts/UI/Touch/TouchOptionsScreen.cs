#nullable enable

using Aurora.Core;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>The options of the on-screen pad (F4-07, uispec.md §3.11). Holding or toggling is with the other controls.</summary>
    public sealed class TouchOptionsScreen : SettingsMenuScreen
    {
        protected override string ContainerName => "touch-options";

        protected override void Build()
        {
            base.Build();
            var page = Container.Q<VisualElement>("touch-options-page");
            page.Clear();
            Slider(page, "ui.touch.size", s => s.TouchSize, (s, step) => s.SetTouchSize(s.TouchSize + step * 0.1f),
                SettingsRange.MinTouchSize, SettingsRange.MaxTouchSize);
            Slider(page, "ui.touch.opacity", s => s.TouchOpacity, (s, step) => s.SetTouchOpacity(s.TouchOpacity + step * 0.1f),
                SettingsRange.MinTouchOpacity, 1f);
            Switch(page, "ui.touch.mirrored", s => s.TouchMirrored, (s, on) => s.SetTouchMirrored(on));
            Switch(page, "ui.touch.effects", s => s.TouchEffects, (s, on) => s.SetTouchEffects(on));
            Button(page, "ui.touch.arrange", () => Find<TouchLayoutScreen>()?.Show());
            Add(new MenuEntry(Container.Q<VisualElement>("touch-options-back"), Hide, isBack: true));
        }
    }
}

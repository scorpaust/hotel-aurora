#nullable enable

using UnityEngine;
using UnityEngine.UIElements;
using Screen = UnityEngine.Device.Screen;

namespace Aurora.UI
{
    /// <summary>
    /// Moving and resizing the pieces of the on-screen pad (F4-07): the pad itself is on show and is dragged
    /// about; the small card in the middle resizes the chosen piece. Everything is saved as it changes.
    /// </summary>
    public sealed class TouchLayoutScreen : MenuScreen
    {
        private const float Step = 0.1f;

        private VisualElement _frame = null!;

        protected override string ContainerName => "touch-layout";
        protected override int Columns => 2;

        protected override void Build()
        {
            _frame = Container.Q<VisualElement>("touch-layout-frame");
            Add(new MenuEntry(Container.Q<VisualElement>("touch-smaller"), () => TouchControls.Current?.ResizeChosen(-Step)));
            Add(new MenuEntry(Container.Q<VisualElement>("touch-larger"), () => TouchControls.Current?.ResizeChosen(Step)));
            Add(new MenuEntry(Container.Q<VisualElement>("touch-reset"), () => TouchControls.Current?.ResetPlaces()));
            Add(new MenuEntry(Container.Q<VisualElement>("touch-layout-back"), Hide, isBack: true));
        }

        protected override bool OnShowing() => base.OnShowing() && TouchControls.Current != null;

        protected override void OnShown()
        {
            base.OnShown();
            TouchControls.Current!.ArrangingFrame = FrameOnScreen;
            TouchControls.Current.SetArranging(true);
        }

        protected override void OnHidden()
        {
            if (TouchControls.Current is { } pad)
                pad.SetArranging(false);
            base.OnHidden();
        }

        /// <summary>In pixels of the screen: what is under the card cannot be dragged through it.</summary>
        private Rect FrameOnScreen()
        {
            var bounds = _frame.worldBound;
            var scale = Screen.width / _frame.panel.visualTree.layout.width;
            return new Rect(bounds.position * scale, bounds.size * scale);
        }
    }
}

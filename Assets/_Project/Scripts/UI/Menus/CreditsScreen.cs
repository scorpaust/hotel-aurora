#nullable enable

using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>Provisional credits on the open guest book (F4-01); the real ones, rolling, are F4-06.</summary>
    public sealed class CreditsScreen : MenuScreen
    {
        protected override string ContainerName => "credits";

        protected override void Build() => Add(new MenuEntry(Container.Q<VisualElement>("credits-back"), Hide, isBack: true));
    }
}

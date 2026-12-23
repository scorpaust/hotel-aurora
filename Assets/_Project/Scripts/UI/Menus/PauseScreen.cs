#nullable enable

using Aurora.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>The pause menu (F4-01, uispec.md §3.7), in Boot. Opens in the game and in a chase, and goes back to either.</summary>
    public sealed class PauseScreen : MenuScreen
    {
        protected override string ContainerName => "pause";

        protected override void Build()
        {
            Add(new MenuEntry(Container.Q<VisualElement>("pause-resume"), Hide, isBack: true));
            Add(new MenuEntry(Container.Q<VisualElement>("pause-book"), () => GuestBookScreen.Current?.Show()));
            Add(new MenuEntry(Container.Q<VisualElement>("pause-options"), () => Find<OptionsScreen>()?.Show()));
            Add(new MenuEntry(Container.Q<VisualElement>("pause-checkpoint"), AskCheckpoint, available: HasCheckpoint));
            Add(new MenuEntry(Container.Q<VisualElement>("pause-menu"), AskMenu));
        }

        protected override void Update()
        {
            base.Update();
            if (IsVisible || InputService == null || UIRouter.Current.InputBlocked || Time.frameCount == UIRouter.Current.ChangedFrame ||
                !Services.TryGet<IGameStateService>(out var state) || state.CurrentState is not (GameState.Playing or GameState.Chase))
                return;
            if (InputService.Gameplay.Pause.WasPressedThisFrame())
                Show();
        }

        private static bool HasCheckpoint() => Services.TryGet<ISaveService>(out var saves) && saves.HasSave(saves.ActiveSlot);

        private static void AskCheckpoint() => Find<ConfirmScreen>()?.Ask("ui.confirm.checkpoint", "ui.confirm.checkpoint.yes", () =>
        {
            UIRouter.Current.CloseAll(resume: false);
            _ = Services.Get<IGameFlowService>().ReloadCheckpointAsync();
        });

        private static void AskMenu() => Find<ConfirmScreen>()?.Ask("ui.confirm.menu", "ui.confirm.menu.yes", () =>
        {
            UIRouter.Current.CloseAll(resume: false);
            _ = Services.Get<IGameFlowService>().ReturnToMenuAsync();
        });
    }
}

#nullable enable

using System;
using UnityEngine;

namespace Aurora.Core
{
    /// <summary>
    /// Moving between the main menu and a game (F4-01): new game, load, back to the last checkpoint
    /// and back to the menu. Nothing of one game is left for the next: scenes, flags and inventory
    /// are cleared. Menus call it; whoever draws the loading curtain listens to BusyChanged.
    /// </summary>
    public interface IGameFlowService
    {
        /// <summary>True from the request until the new place is ready: no screen may open meanwhile.</summary>
        bool IsBusy { get; }

        event Action<bool>? BusyChanged;

        /// <summary>The content warning was already seen in this session.</summary>
        bool SplashSeen { get; set; }

        /// <summary>True once after a game could not be opened or started, for the menu to say so.</summary>
        bool TakeFailure();

        /// <summary>The slot saved most recently, or 0 if there is none ("Continuar").</summary>
        int LatestSlot { get; }

        /// <summary>Starts from zero in this slot, replacing whatever it had.</summary>
        Awaitable<bool> StartNewGameAsync(int slot);

        Awaitable<bool> LoadGameAsync(int slot);

        Awaitable<bool> ReloadCheckpointAsync();

        Awaitable ReturnToMenuAsync();
    }
}

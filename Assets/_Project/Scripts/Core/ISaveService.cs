#nullable enable

using System;
using UnityEngine;

namespace Aurora.Core
{
    /// <summary>
    /// Saving and loading progress (codespec.md §7): 3 slots, automatic checkpoints, no manual
    /// save anywhere in the game. Abstracts disk vs the browser's IndexedDB (and Steam Cloud
    /// later, F7-02). Implemented in Aurora.Persistence.
    /// </summary>
    public interface ISaveService
    {
        int SlotCount { get; }
        int ActiveSlot { get; }

        /// <summary>True while a load is putting things back (flags, inventory, room).</summary>
        bool IsRestoring { get; }

        /// <summary>The room/spawn of the last checkpoint saved or loaded this session.</summary>
        RoomDestination LastCheckpoint { get; }

        event Action<int>? Saved;
        event Action<int>? Loaded;

        void SetActiveSlot(int slot);
        bool HasSave(int slot);
        SaveSummary? GetSummary(int slot);

        /// <summary>
        /// Writes the current state to the active slot, tagged with this checkpoint. Pass an
        /// invalid destination to keep the last known checkpoint (e.g. a debug save).
        /// </summary>
        Awaitable<bool> SaveAsync(RoomDestination checkpoint);

        /// <summary>
        /// F4-01: a new game in this slot. Replaces what it had, starts the clock at zero and writes a
        /// first save at <paramref name="start"/>. Flags and inventory must already be clear.
        /// </summary>
        Awaitable<bool> StartNewGameAsync(int slot, RoomDestination start);

        /// <summary>Restores flags, inventory and the checkpoint's room/spawn from a slot.</summary>
        Awaitable<bool> LoadAsync(int slot);

        /// <summary>"Voltar ao último checkpoint": reloads the active slot.</summary>
        Awaitable<bool> ReloadLastCheckpointAsync();

        Awaitable DeleteAsync(int slot);
    }
}

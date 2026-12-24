#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using Aurora.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aurora.Persistence
{
    /// <summary>
    /// ISaveService over a SaveSlotStore (F1-06). Gathers state only through Core services
    /// (flags, inventory) and restores the location through IRoomTransitionService, so this
    /// assembly never references Gameplay/Hotel (codespec.md §4).
    ///
    /// File work runs on a background thread on PC (Unity's Awaitable, no Task.Run/Thread) and
    /// on the main thread on the Web — where it only touches the in-memory IDBFS — followed by
    /// an explicit flush to IndexedDB (WebSaveSync).
    /// </summary>
    public sealed class SaveService : ISaveService
    {
        private const int LocationWaitFrames = 120;

        private readonly SaveSlotStore _store;
        private readonly ItemCatalog? _catalog;
        private readonly Dictionary<int, SaveSummary?> _summaries = new();

        private float _playTimeBase;
        private float _sessionStart;
        private bool _busy;

        public SaveService(SaveSlotStore store, ItemCatalog? catalog)
        {
            _store = store;
            _catalog = catalog;
            _sessionStart = Time.realtimeSinceStartup;
        }

        public int SlotCount => SaveSlotStore.SlotCount;
        public int ActiveSlot { get; private set; } = 1;
        public RoomDestination LastCheckpoint { get; private set; }
        public LoadOutcome LastLoadOutcome { get; private set; } = LoadOutcome.Empty;
        public bool IsRestoring { get; private set; }

        public event Action<int>? Saved;
        public event Action<int>? Loaded;

        private float PlayTime => _playTimeBase + (Time.realtimeSinceStartup - _sessionStart);

        public void SetActiveSlot(int slot) => ActiveSlot = Mathf.Clamp(slot, 1, SlotCount);

        public bool HasSave(int slot) => _store.HasSave(slot);

        public SaveSummary? GetSummary(int slot)
        {
            if (_summaries.TryGetValue(slot, out var cached))
                return cached;

            var summary = _store.Load(slot, out var data) is LoadOutcome.Loaded or LoadOutcome.RecoveredFromBackup
                ? ToSummary(data)
                : null;
            _summaries[slot] = summary;
            return summary;
        }

        public async Awaitable<bool> SaveAsync(RoomDestination checkpoint)
        {
            if (_busy)
                return false;

            if (checkpoint.IsValid)
                LastCheckpoint = checkpoint;

            var data = Capture();
            _busy = true;
            try
            {
                await StorageTask.RunAsync(() => _store.Save(data));
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveService] Saving slot {data.Slot} failed: {e.Message}");
                return false;
            }
            finally
            {
                _busy = false;
            }

            _summaries[data.Slot] = ToSummary(data);
            Saved?.Invoke(data.Slot);
            return true;
        }

        public async Awaitable<bool> StartNewGameAsync(int slot, RoomDestination start)
        {
            if (_busy)
                return false;

            // Written over the old one (which stays as .bak): if the write fails, nothing was lost.
            SetActiveSlot(slot);
            _playTimeBase = 0f;
            _sessionStart = Time.realtimeSinceStartup;
            return await SaveAsync(start);
        }

        public async Awaitable<bool> LoadAsync(int slot)
        {
            if (_busy)
                return false;

            slot = Mathf.Clamp(slot, 1, SlotCount);
            SaveData data = null!;
            var outcome = LoadOutcome.Empty;

            _busy = true;
            try
            {
                await StorageTask.RunAsync(() => outcome = _store.Load(slot, out data));
            }
            finally
            {
                _busy = false;
            }

            LastLoadOutcome = outcome;
            switch (outcome)
            {
                case LoadOutcome.Empty:
                    return false;
                case LoadOutcome.Corrupted:
                    Debug.LogWarning($"[SaveService] Slot {slot} is unreadable (and so is its backup); treating it as empty.");
                    return false;
                case LoadOutcome.RecoveredFromBackup:
                    Debug.LogWarning($"[SaveService] Slot {slot} was unreadable; restored from its backup.");
                    break;
            }

            ActiveSlot = slot;
            _playTimeBase = data.PlayTimeSeconds;
            _sessionStart = Time.realtimeSinceStartup;
            _summaries[slot] = ToSummary(data);

            IsRestoring = true;
            try
            {
                RestoreFlags(data);
                RestoreInventory(data);
                if (Services.TryGet<IInputService>(out var input))
                    input.Held.ReleaseAll();
                if (Services.TryGet<IAudioService>(out var audio))
                    audio.BossFight = false; // the checkpoint is before the confrontation
                LastCheckpoint = new RoomDestination(data.RoomId, data.SpawnId, data.SceneName);
                await RestoreLocationAsync(LastCheckpoint);
            }
            finally
            {
                IsRestoring = false;
            }

            Loaded?.Invoke(slot);
            return true;
        }

        public Awaitable<bool> ReloadLastCheckpointAsync() => LoadAsync(ActiveSlot);

        public async Awaitable DeleteAsync(int slot)
        {
            slot = Mathf.Clamp(slot, 1, SlotCount);
            await StorageTask.RunAsync(() => _store.Delete(slot));
            _summaries[slot] = null;
        }

        private SaveData Capture()
        {
            var data = new SaveData
            {
                Slot = ActiveSlot,
                TimestampUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                SceneName = LastCheckpoint.SceneName ?? string.Empty,
                RoomId = LastCheckpoint.RoomId ?? string.Empty,
                SpawnId = LastCheckpoint.SpawnId ?? string.Empty,
                PlayTimeSeconds = PlayTime
            };

            if (Services.TryGet<IWorldFlagsService>(out var flags))
            {
                foreach (var pair in flags.Snapshot())
                    data.Flags[pair.Key] = pair.Value;
            }

            if (Services.TryGet<IInventoryService>(out var inventory))
            {
                foreach (var tool in inventory.Tools)
                    data.InventoryItems.Add(tool.Id);
                foreach (var keyItem in inventory.KeyItems)
                    data.InventoryItems.Add(keyItem.Id);
                data.ActiveToolId = inventory.ActiveTool != null ? inventory.ActiveTool.Id : string.Empty;
            }

            return data;
        }

        private static void RestoreFlags(SaveData data)
        {
            if (Services.TryGet<IWorldFlagsService>(out var flags))
                flags.ReplaceAll(data.Flags);
        }

        private void RestoreInventory(SaveData data)
        {
            if (!Services.TryGet<IInventoryService>(out var inventory))
                return;

            inventory.Clear();
            ItemDefinition? active = null;

            foreach (var id in data.InventoryItems)
            {
                if (_catalog == null || !_catalog.TryGet(id, out var item))
                {
                    Debug.LogWarning($"[SaveService] Saved item '{id}' is not in the ItemCatalog; skipped.");
                    continue;
                }

                inventory.AddItem(item);
                if (item.Id == data.ActiveToolId)
                    active = item;
            }

            if (active != null)
                inventory.Equip(active);
        }

        private static async Awaitable RestoreLocationAsync(RoomDestination destination)
        {
            // Loading always ends in Playing — also for a save without a room (e.g. a debug save
            // made before any checkpoint), which previously left a Paused game frozen. A room
            // transition is also only allowed from Playing.
            if (Services.TryGet<IGameStateService>(out var gameState) && gameState.CurrentState != GameState.Playing)
                gameState.SetState(GameState.Playing);

            if (!destination.IsValid)
                return;

            if (destination.IsCrossScene && !SceneManager.GetSceneByName(destination.SceneName).isLoaded &&
                Services.TryGet<ISceneService>(out var scenes))
            {
                await scenes.LoadAdditiveAsync(destination.SceneName);
            }

            // The room's own RoomTransitionController registers itself in Start().
            IRoomTransitionService? transitions = null;
            for (var i = 0; i < LocationWaitFrames; i++)
            {
                if (Services.TryGet<IRoomTransitionService>(out var found))
                {
                    transitions = found;
                    break;
                }

                await Awaitable.NextFrameAsync();
            }

            if (transitions == null)
            {
                Debug.LogWarning($"[SaveService] No IRoomTransitionService to restore room '{destination.RoomId}'.");
                return;
            }

            var sameScene = new RoomDestination(destination.RoomId, destination.SpawnId);
            await transitions.RequestTransitionAsync(new RoomTransitionRequest(RoomConnectionType.Door, sameScene, string.Empty, 0, default));
        }

        private static SaveSummary ToSummary(SaveData data) =>
            new(data.Slot, data.TimestampUtc, data.RoomId, data.PlayTimeSeconds);
    }
}

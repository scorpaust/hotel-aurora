#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aurora.Core
{
    /// <summary>IGameFlowService over the other Core services. Waits in real time: the pause menu stops the clock.</summary>
    public sealed class GameFlowService : IGameFlowService
    {
        public const string BootScene = "Boot";
        public const string MainMenuScene = "MainMenu";

        private readonly RoomDestination _start;
        private readonly float _curtainSeconds;

        /// <param name="start">Where a new game begins (scene, room and spawn).</param>
        /// <param name="curtainSeconds">Time for the loading curtain to cover the screen.</param>
        public GameFlowService(RoomDestination start, float curtainSeconds = 0.35f)
        {
            _start = start;
            _curtainSeconds = curtainSeconds;
        }

        public bool IsBusy { get; private set; }
        public bool SplashSeen { get; set; }

        public event Action<bool>? BusyChanged;

        public int LatestSlot
        {
            get
            {
                if (!Services.TryGet<ISaveService>(out var saves))
                    return 0;
                var latest = 0;
                var newest = string.Empty;
                for (var slot = 1; slot <= saves.SlotCount; slot++)
                {
                    // ISO 8601 in UTC: the order of the text is the order in time.
                    if (saves.GetSummary(slot) is not { } summary || (latest != 0 && string.CompareOrdinal(summary.TimestampUtc, newest) <= 0))
                        continue;
                    latest = slot;
                    newest = summary.TimestampUtc;
                }

                return latest;
            }
        }

        public Awaitable<bool> StartNewGameAsync(int slot) => RunAsync(async () =>
        {
            var saves = Services.Get<ISaveService>();
            ForgetGame();
            // The first save goes in at once, so the slot exists and "Continuar" works from the start.
            if (!await saves.StartNewGameAsync(slot, _start))
                return false;
            return await EnterAsync(slot);
        });

        public Awaitable<bool> LoadGameAsync(int slot) => RunAsync(() => EnterAsync(slot));

        public Awaitable<bool> ReloadCheckpointAsync() => RunAsync(async () =>
        {
            if (await Services.Get<ISaveService>().ReloadLastCheckpointAsync())
                return true;
            Resume();
            return false;
        });

        public async Awaitable ReturnToMenuAsync() => await RunAsync(async () =>
        {
            await ShowMenuAsync();
            return true;
        });

        private async Awaitable<bool> RunAsync(Func<Awaitable<bool>> work)
        {
            if (IsBusy)
                return false;

            IsBusy = true;
            BusyChanged?.Invoke(true);
            try
            {
                var end = Time.realtimeSinceStartup + _curtainSeconds;
                while (Time.realtimeSinceStartup < end)
                    await Awaitable.NextFrameAsync();
                return await work();
            }
            catch (Exception e)
            {
                Debug.LogError($"[GameFlowService] {e}");
                return false;
            }
            finally
            {
                IsBusy = false;
                BusyChanged?.Invoke(false);
            }
        }

        private async Awaitable<bool> EnterAsync(int slot)
        {
            var saves = Services.Get<ISaveService>();
            var scenes = Services.Get<ISceneService>();
            await scenes.UnloadAllExceptAsync(BootScene);
            var loaded = await saves.LoadAsync(slot);
            var target = saves.LastCheckpoint.IsCrossScene ? saves.LastCheckpoint.SceneName : _start.SceneName;
            if (loaded && !scenes.IsLoaded(target))
                await scenes.LoadAdditiveAsync(target); // a save made before any checkpoint

            if (loaded && scenes.IsLoaded(target))
                return true;

            // Unreadable save or a missing scene: never leave the player looking at nothing.
            await ShowMenuAsync();
            return false;
        }

        private static async Awaitable ShowMenuAsync()
        {
            var scenes = Services.Get<ISceneService>();
            Services.Get<IGameStateService>().SetState(GameState.MainMenu);
            await scenes.UnloadAllExceptAsync(BootScene);
            ForgetGame();
            await scenes.LoadAdditiveAsync(MainMenuScene);
        }

        private static void Resume()
        {
            var state = Services.Get<IGameStateService>();
            if (state.CurrentState == GameState.Paused)
                state.SetState(GameState.Playing);
        }

        private static void ForgetGame()
        {
            if (Services.TryGet<IWorldFlagsService>(out var flags))
                flags.ReplaceAll(new Dictionary<string, int>());
            if (Services.TryGet<IInventoryService>(out var inventory))
                inventory.Clear();
        }
    }
}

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
        private bool _failed;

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

        public bool TakeFailure()
        {
            var failed = _failed;
            _failed = false;
            return failed;
        }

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
            {
                _failed = true;
                return false;
            }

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
                    await Awaitable.NextFrameAsync(Application.exitCancellationToken);
                return await work();
            }
            catch (OperationCanceledException)
            {
                return false; // the game is closing
            }
            catch (Exception e)
            {
                // Half of one place and half of another: the menu is the only safe ground.
                Debug.LogError($"[GameFlowService] {e}");
                _failed = true;
                await RescueAsync();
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
            await scenes.UnloadAllExceptAsync(BootScene, Application.exitCancellationToken);
            var loaded = await saves.LoadAsync(slot);
            var target = saves.LastCheckpoint.IsCrossScene ? saves.LastCheckpoint.SceneName : _start.SceneName;
            if (loaded && !scenes.IsLoaded(target))
                await scenes.LoadAdditiveAsync(target); // a save made before any checkpoint

            if (loaded && scenes.IsLoaded(target))
                return true;

            // Unreadable save or a missing scene: never leave the player looking at nothing.
            _failed = true;
            await ShowMenuAsync();
            return false;
        }

        private static async Awaitable RescueAsync()
        {
            try
            {
                await ShowMenuAsync();
            }
            catch (Exception e)
            {
                Debug.LogError($"[GameFlowService] Could not return to the menu: {e}");
            }
        }

        private static async Awaitable ShowMenuAsync()
        {
            var scenes = Services.Get<ISceneService>();
            var state = Services.Get<IGameStateService>();
            if (state.CurrentState is GameState.Transition or GameState.Dialogue or GameState.Cutscene or GameState.Chase)
                state.SetState(GameState.Playing); // the only way out of these
            state.SetState(GameState.MainMenu);
            await scenes.UnloadAllExceptAsync(BootScene, Application.exitCancellationToken);
            ForgetGame();
            await scenes.LoadAdditiveAsync(MainMenuScene, Application.exitCancellationToken);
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

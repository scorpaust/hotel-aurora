#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using Aurora.Core;
using Aurora.Persistence;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aurora.Tests.PlayMode
{
    /// <summary>F4-01: between the menu and a game, with a real save folder and pretend scenes.</summary>
    public class GameFlowPlayModeTests
    {
        private string _root = string.Empty;
        private SaveSlotStore _store = null!;
        private FakeScenes _scenes = null!;
        private FakeRooms _rooms = null!;
        private GameFlowService _flow = null!;
        private IGameStateService _state = null!;
        private readonly List<Action> _restore = new();

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "AuroraFlowTests_" + Guid.NewGuid().ToString("N"));
            _store = new SaveSlotStore(new FileSaveStorage(_root));
            _scenes = new FakeScenes();
            _rooms = new FakeRooms();
            Swap<IGameStateService>(_state = new GameStateService());
            Swap<ISaveService>(new SaveService(_store, null));
            Swap<ISceneService>(_scenes);
            Swap<IRoomTransitionService>(_rooms);
            Swap<IWorldFlagsService>(new WorldFlagsService());
            Swap<IInventoryService>(new Inventory());
            _state.SetState(GameState.MainMenu);
            _scenes.Loaded.UnionWith(new[] { "Boot", "MainMenu" });
            _flow = new GameFlowService(new RoomDestination("RoomA", "Spawn_A", "Start"), 0f);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var restore in _restore)
                restore();
            _restore.Clear();
            Time.timeScale = 1f;
            if (Directory.Exists(_root))
                Directory.Delete(_root, true);
        }

        private void Swap<T>(T fake) where T : class
        {
            var before = Services.TryGet<T>(out var real) ? real : null;
            Services.Register(fake);
            _restore.Add(() =>
            {
                Services.Unregister(fake);
                if (before != null)
                    Services.Register(before);
            });
        }

        private IEnumerator Finish()
        {
            var end = Time.realtimeSinceStartup + 5f;
            while (_flow.IsBusy && Time.realtimeSinceStartup < end)
                yield return null;
            Assert.IsFalse(_flow.IsBusy, "it always ends");
        }

        [UnityTest]
        public IEnumerator NewGame_StartsClean_AndIsSavedAtOnce_ThenTheMenuForgetsIt()
        {
            Services.Get<IWorldFlagsService>().SetFlag("other.game", 1);
            _ = _flow.StartNewGameAsync(2);
            Assert.IsTrue(_flow.IsBusy);
            yield return Finish();

            Assert.AreEqual(GameState.Playing, _state.CurrentState);
            CollectionAssert.AreEquivalent(new[] { "Boot", "Start" }, _scenes.Loaded);
            Assert.AreEqual("RoomA", _rooms.LastRoom);
            Assert.AreEqual(0, Services.Get<IWorldFlagsService>().GetFlag("other.game"));
            Assert.AreEqual(2, _flow.LatestSlot);
            Assert.IsFalse(_flow.TakeFailure());

            Services.Get<IWorldFlagsService>().SetFlag("this.game", 1);
            _ = _flow.ReturnToMenuAsync();
            yield return Finish();
            Assert.AreEqual(GameState.MainMenu, _state.CurrentState);
            CollectionAssert.AreEquivalent(new[] { "Boot", "MainMenu" }, _scenes.Loaded);
            Assert.AreEqual(0, Services.Get<IWorldFlagsService>().GetFlag("this.game"));
        }

        [UnityTest]
        public IEnumerator AnUnreadableSave_GoesBackToTheMenu_AndSaysSo()
        {
            Directory.CreateDirectory(_root);
            File.WriteAllText(Path.Combine(_root, SaveSlotStore.FileNameOf(1)), "not a save");
            LogAssert.Expect(LogType.Warning, new Regex("unreadable"));
            _ = _flow.LoadGameAsync(1);
            yield return Finish();
            Assert.AreEqual(GameState.MainMenu, _state.CurrentState);
            Assert.IsTrue(_scenes.IsLoaded("MainMenu"));
            Assert.IsTrue(_flow.TakeFailure());
            Assert.IsFalse(_flow.TakeFailure(), "said once");
        }

        [UnityTest]
        public IEnumerator SomethingBreakingHalfWay_NeverLeavesThePlayerWithNothing()
        {
            _scenes.FailOn = "Start";
            LogAssert.Expect(LogType.Error, new Regex("GameFlowService"));
            _ = _flow.StartNewGameAsync(1);
            yield return Finish();
            Assert.AreEqual(GameState.MainMenu, _state.CurrentState);
            Assert.IsTrue(_scenes.IsLoaded("MainMenu"));
            Assert.IsTrue(_flow.TakeFailure());
        }

        [UnityTest]
        public IEnumerator Settings_AreThereNextTime_EvenAfterManyQuickChanges()
        {
            var settings = new SettingsService(_store);
            var changes = 0;
            settings.Changed += () => changes++;
            for (var i = 0; i <= 20; i++)
                settings.SetMasterVolume(i * 0.05f - 0.35f);
            settings.SetLanternSensitivity(9f);
            Assert.AreEqual(22, changes);

            var end = Time.realtimeSinceStartup + 3f;
            var read = _store.LoadSettings();
            while ((Mathf.Abs(read.MasterVolume - 0.65f) > 0.001f || read.LanternSensitivity < 2f) && Time.realtimeSinceStartup < end)
            {
                yield return null;
                read = _store.LoadSettings();
            }

            var again = new SettingsService(_store);
            Assert.AreEqual(0.65f, again.MasterVolume, 0.001f);
            Assert.AreEqual(SettingsRange.MaxSensitivity, again.LanternSensitivity, 0.001f, "kept within its limits");
            again.ResetToDefaults();
            Assert.AreEqual(SettingsRange.DefaultVolume, again.MasterVolume);
            yield return new WaitForSecondsRealtime(0.2f);
        }

        private sealed class FakeScenes : ISceneService
        {
            public readonly HashSet<string> Loaded = new();
            public string FailOn = string.Empty;
            public event Action<string, float>? LoadProgressChanged { add { } remove { } }

            public async Awaitable LoadAdditiveAsync(string sceneName, CancellationToken cancellationToken = default)
            {
                await Awaitable.NextFrameAsync(cancellationToken);
                if (sceneName == FailOn)
                    throw new InvalidOperationException("no such scene");
                Loaded.Add(sceneName);
            }

            public async Awaitable UnloadAsync(string sceneName, CancellationToken cancellationToken = default)
            {
                await Awaitable.NextFrameAsync(cancellationToken);
                Loaded.Remove(sceneName);
            }

            public bool IsLoaded(string sceneName) => Loaded.Contains(sceneName);

            public async Awaitable UnloadAllExceptAsync(string sceneName, CancellationToken cancellationToken = default)
            {
                await Awaitable.NextFrameAsync(cancellationToken);
                Loaded.RemoveWhere(s => s != sceneName);
            }
        }

        private sealed class FakeRooms : IRoomTransitionService
        {
            public string LastRoom = string.Empty;
            public bool IsTransitioning => false;

            public async Awaitable RequestTransitionAsync(RoomTransitionRequest request, CancellationToken cancellationToken = default)
            {
                LastRoom = request.Destination.RoomId;
                await Awaitable.NextFrameAsync(cancellationToken);
            }

            public bool PlaceInstantly(Vector2 position) => false;
        }
    }
}

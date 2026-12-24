#nullable enable

using System.Collections;
using System.IO;
using Aurora.Core;
using Aurora.Gameplay;
using Aurora.Hotel;
using Aurora.Persistence;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aurora.Tests.PlayMode
{
    // F1-06 "Testes": a checkpoint saves once per visit, with a real SaveService writing to a
    // temporary folder.
    public class CheckpointPlayModeTests
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/Characters/PFB_TomasPreview.prefab";

        private string _root = string.Empty;
        private SaveSlotStore _store = null!;
        private SaveService _saves = null!;
        private GameObject _tomas = null!;
        private PlayerController _player = null!;
        private Checkpoint _checkpoint = null!;
        private Vector3 _outside;
        private Vector3 _inside;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "AuroraCheckpointTests_" + System.Guid.NewGuid().ToString("N"));
            _store = new SaveSlotStore(new FileSaveStorage(_root));
            _saves = new SaveService(_store, null);
            Services.Register<ISaveService>(_saves);

            if (!Services.TryGet<IGameStateService>(out var gameState))
            {
                gameState = new GameStateService();
                Services.Register(gameState);
            }
            if (gameState.CurrentState != GameState.Playing)
                gameState.SetState(GameState.Playing);

            if (!Services.TryGet<IWorldFlagsService>(out _))
                Services.Register<IWorldFlagsService>(new WorldFlagsService());
            Services.Get<IWorldFlagsService>().SetFlag("test.f1_06.checkpoint", 42);

            _tomas = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
            _player = _tomas.GetComponent<PlayerController>();
            _outside = _tomas.transform.position;
            _inside = _outside + new Vector3(4f, 0f, 0f);

            var go = new GameObject("TestCheckpoint");
            go.transform.position = _inside;
            var collider = go.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(1.5f, 3f);
            _checkpoint = go.AddComponent<Checkpoint>();
            _checkpoint.Configure("TestRoom", "TestSpawn", null);
        }

        [TearDown]
        public void TearDown()
        {
            if (_checkpoint != null)
                Object.Destroy(_checkpoint.gameObject);
            if (_tomas != null)
                Object.Destroy(_tomas);
            if (Directory.Exists(_root))
                Directory.Delete(_root, recursive: true);
        }

        private IEnumerator MoveTo(Vector3 position)
        {
            _player.WarpTo(position);
            // Trigger callbacks run on the physics step; give the async save time to land.
            for (var i = 0; i < 4; i++)
                yield return new WaitForFixedUpdate();
            for (var i = 0; i < 10; i++)
                yield return null;
        }

        [UnityTest]
        public IEnumerator EnteringSavesOnce_StayingDoesNotSaveAgain_ReturningDoes()
        {
            yield return MoveTo(_inside);
            Assert.AreEqual(1, _checkpoint.SaveCount, "entering saves");
            Assert.IsTrue(_store.HasSave(_saves.ActiveSlot));

            yield return MoveTo(_inside + new Vector3(0.2f, 0f, 0f));
            Assert.AreEqual(1, _checkpoint.SaveCount, "moving inside the same visit does not save again");

            yield return MoveTo(_outside);
            yield return MoveTo(_inside);
            Assert.AreEqual(2, _checkpoint.SaveCount, "a new visit saves again");

            Assert.AreEqual(LoadOutcome.Loaded, _store.Load(_saves.ActiveSlot, out var data));
            Assert.AreEqual("TestRoom", data.RoomId);
            Assert.AreEqual("TestSpawn", data.SpawnId);
            Assert.AreEqual(42, data.Flags["test.f1_06.checkpoint"]);
        }

        // Regression (F1-06 manual test): a debug save made before any checkpoint has no room;
        // loading it from the (pausing) debug menu left the game Paused with time stopped.
        [UnityTest]
        public IEnumerator LoadingASaveWithoutRoom_WhilePaused_ResumesPlaying()
        {
            _store.Save(new SaveData { Slot = 3, Flags = { ["test.f1_06.loaded"] = 7 } });
            var gameState = Services.Get<IGameStateService>();
            gameState.SetState(GameState.Paused);
            Assert.AreEqual(0f, Time.timeScale);

            var load = _saves.LoadAsync(3).GetAwaiter();
            while (!load.IsCompleted)
                yield return null;

            Assert.IsTrue(load.GetResult());
            Assert.AreEqual(GameState.Playing, gameState.CurrentState);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(7, Services.Get<IWorldFlagsService>().GetFlag("test.f1_06.loaded"));
        }

        // F4-03: the checkpoint is before the confrontation, so its music must not survive a load.
        [UnityTest]
        public IEnumerator Loading_EndsTheConfrontationMusic()
        {
            Services.TryGet<IAudioService>(out var before);
            var audio = new FakeAudio { BossFight = true };
            Services.Register<IAudioService>(audio);
            try
            {
                _store.Save(new SaveData { Slot = 3 });
                var load = _saves.LoadAsync(3).GetAwaiter();
                while (!load.IsCompleted)
                    yield return null;

                Assert.IsTrue(load.GetResult());
                Assert.IsFalse(audio.BossFight);
            }
            finally
            {
                Services.Unregister<IAudioService>(audio);
                if (before != null)
                    Services.Register(before);
            }
        }

        private sealed class FakeAudio : IAudioService
        {
            public bool MenuOpen { get; set; }
            public bool Hidden { get; set; }
            public bool InMemory { get; set; }
            public bool BossFight { get; set; }
        }
    }
}

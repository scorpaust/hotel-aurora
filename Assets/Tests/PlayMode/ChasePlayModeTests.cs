#nullable enable

using System.Collections;
using Aurora.Core;
using Aurora.Gameplay;
using Aurora.Hotel;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aurora.Tests.PlayMode
{
    // F3-02 "Testes / PlayMode: apanhado → respawn → estado Chase reiniciado" (≤ 3 s, clean state).
    public class ChasePlayModeTests
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/Characters/PFB_TomasPreview.prefab";
        private const string OwnedFlag = "perseguicao.teste_pm.grade";
        private static readonly Vector3 Origin = new(600f, 0.78f, 0f);

        private GameObject _tomas = null!;
        private GameObject _root = null!;
        private ChaseSequence _sequence = null!;
        private Chaser _chaser = null!;
        private ChaseObstacle _door = null!;
        private Transform _restart = null!;
        private GameEventString _caught = null!;
        private GameEvent _restarted = null!;
        private IGameStateService _state = null!;
        private IWorldFlagsService _flags = null!;
        private string? _caughtKey;
        private int _restarts;

        [SetUp]
        public void SetUp()
        {
            _caughtKey = null;
            _restarts = 0;
            if (!Services.TryGet(out _state))
            {
                _state = new GameStateService();
                Services.Register(_state);
            }

            if (!Services.TryGet(out _flags))
            {
                _flags = new WorldFlagsService();
                Services.Register(_flags);
            }

            if (_state.CurrentState == GameState.Chase || _state.CurrentState == GameState.GameOver)
                _state.SetState(GameState.Playing);
            if (_state.CurrentState != GameState.Playing)
                _state.SetState(GameState.Playing);
            _flags.SetFlag("perseguicao.teste_pm.concluida", 0);
            _flags.SetFlag(ChaseSequence.TotalCaughtFlag, 0);

            _tomas = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), Origin, Quaternion.identity);

            _root = new GameObject("TestChase");
            var start = Point("Start", 1f);
            _restart = Point("Restart", 2f);
            var finish = Point("Finish", 60f);

            var doorGo = new GameObject("Door");
            doorGo.transform.SetParent(_root.transform);
            doorGo.transform.position = Origin + new Vector3(10f, -0.78f, 0f);
            _door = doorGo.AddComponent<ChaseObstacle>();

            var chaserGo = new GameObject("Chaser");
            chaserGo.transform.SetParent(_root.transform);
            chaserGo.transform.position = Origin + new Vector3(-10f, 0f, 0f);
            _chaser = chaserGo.AddComponent<Chaser>();

            _caught = ScriptableObject.CreateInstance<GameEventString>();
            _caught.name = "SO_TestChaseCaught";
            _restarted = ScriptableObject.CreateInstance<GameEvent>();
            _restarted.name = "SO_TestChaseRestarted";
            _caught.Register(OnCaught);
            _restarted.Register(OnRestarted);

            var sequenceGo = new GameObject("Sequence");
            sequenceGo.SetActive(false);
            sequenceGo.transform.SetParent(_root.transform);
            _sequence = sequenceGo.AddComponent<ChaseSequence>();
            _sequence.Configure("teste_pm", _chaser, new[] { _door }, start, _restart, finish, null, new[] { OwnedFlag });
            _sequence.ConfigureLines(new[] { "hotel.caught.01", "hotel.caught.02" }, new[] { "beatriz.caught.01" });
            _sequence.ConfigureFeedback(_caught, _restarted, null, null, null);
            sequenceGo.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            _caught.Unregister(OnCaught);
            _restarted.Unregister(OnRestarted);
            Object.Destroy(_root);
            Object.Destroy(_tomas);
            Object.Destroy(_caught);
            Object.Destroy(_restarted);
            if (_state.CurrentState == GameState.Chase || _state.CurrentState == GameState.GameOver)
                _state.SetState(GameState.Playing);
            _flags.SetFlag(OwnedFlag, 0);
            _flags.SetFlag("perseguicao.teste_pm.apanhado", 0);
            _flags.SetFlag(ChaseSequence.TotalCaughtFlag, 0);
        }

        private void OnCaught(string key) => _caughtKey = key;
        private void OnRestarted() => _restarts++;

        private Transform Point(string name, float x)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root.transform);
            go.transform.position = Origin + new Vector3(x, 0f, 0f);
            return go.transform;
        }

        [UnityTest]
        public IEnumerator Caught_RestartsTheChaseInUnderThreeSeconds_WithACleanState()
        {
            var player = _tomas.GetComponent<PlayerController>();
            player.WarpTo(Origin + new Vector3(3f, 0f, 0f)); // past the start line
            yield return null;
            yield return null;
            Assert.AreEqual(GameState.Chase, _state.CurrentState, "crossing the start line starts the chase");
            Assert.IsTrue(_sequence.IsRunning);

            // Dirty the world: the door shut, the chase's own flag set.
            _door.Interact(new InteractionContext(_tomas));
            Assert.IsTrue(_door.IsBlocking);
            _flags.SetFlag(OwnedFlag, 1);

            // Walk straight into the chaser.
            player.WarpTo(new Vector3(_chaser.transform.position.x + 0.3f, Origin.y, 0f));
            yield return null;
            yield return null;
            Assert.AreEqual(GameState.GameOver, _state.CurrentState, "caught");
            Assert.AreEqual("hotel.caught.01", _caughtKey, "the first catch shows the first line");

            var caughtAt = Time.time;
            while (_state.CurrentState != GameState.Chase && Time.time - caughtAt < 4f)
                yield return null;

            Assert.AreEqual(GameState.Chase, _state.CurrentState, "back in the chase");
            Assert.LessOrEqual(Time.time - caughtAt, 3f, "spec: restart within 3 s");
            Assert.AreEqual(1, _restarts);
            Assert.AreEqual(_restart.position.x, _tomas.transform.position.x, 0.2f, "Tomás at the restart point");
            Assert.IsTrue(_door.IsIdle, "obstacles put back");
            Assert.AreEqual(0, _flags.GetFlag(OwnedFlag), "the chase's own flags cleared");
            Assert.IsTrue(_chaser.IsRunning);
            Assert.AreEqual(_sequence.Settings.StartBehind, _tomas.transform.position.x - _chaser.transform.position.x, 0.3f,
                "the chaser starts behind him again");
        }

        [UnityTest]
        public IEnumerator ShutDoor_HoldsTheChaserUp_ThenItBreaksThrough()
        {
            var player = _tomas.GetComponent<PlayerController>();
            player.WarpTo(Origin + new Vector3(14f, 0f, 0f));
            yield return null;
            yield return null;
            Assert.AreEqual(GameState.Chase, _state.CurrentState);
            _door.Interact(new InteractionContext(_tomas));

            // Chaser just before the door.
            _chaser.transform.position = new Vector3(_door.X - 1f, _chaser.transform.position.y, 0f);
            var end = Time.time + 2.5f; // 1 s start delay + accelerating to the door
            while (!_chaser.IsHeldUp && Time.time < end)
                yield return null;
            Assert.IsTrue(_chaser.IsHeldUp, "stops at the shut door");
            Assert.Less(_chaser.transform.position.x, _door.X);

            end = Time.time + _door.DelaySeconds + 0.5f;
            while (_door.IsBlocking && Time.time < end)
                yield return null;
            Assert.IsFalse(_door.IsBlocking, "breaks through after the delay");
            Assert.IsFalse(_chaser.IsHeldUp);
        }

        [UnityTest]
        public IEnumerator ReachingTheFinish_EndsTheChase_AndItDoesNotStartAgain()
        {
            var player = _tomas.GetComponent<PlayerController>();
            player.WarpTo(Origin + new Vector3(3f, 0f, 0f));
            yield return null;
            yield return null;
            Assert.AreEqual(GameState.Chase, _state.CurrentState);

            player.WarpTo(Origin + new Vector3(61f, 0f, 0f));
            yield return null;
            Assert.AreEqual(GameState.Playing, _state.CurrentState);
            Assert.IsTrue(_sequence.IsDone);
            Assert.AreEqual(1, _flags.GetFlag("perseguicao.teste_pm.concluida"));

            player.WarpTo(Origin + new Vector3(3f, 0f, 0f));
            yield return null;
            yield return null;
            Assert.AreEqual(GameState.Playing, _state.CurrentState, "a won chase stays won");
        }

        [UnityTest]
        public IEnumerator GoingThroughADoor_TheChaserComesInBehind_AndTheChaseGoesOn()
        {
            var player = _tomas.GetComponent<PlayerController>();
            player.WarpTo(Origin + new Vector3(3f, 0f, 0f));
            yield return null;
            yield return null;
            Assert.AreEqual(GameState.Chase, _state.CurrentState);

            // A door: Transition while the room changes, then back to Chase (not Playing).
            _state.SetState(GameState.Transition);
            player.WarpTo(Origin + new Vector3(40f, 0f, 0f));
            _state.SetState(GameState.Chase);
            yield return null;

            Assert.IsTrue(_sequence.IsRunning, "the chase goes on in the next room");
            var gap = _tomas.transform.position.x - _chaser.transform.position.x;
            Assert.GreaterOrEqual(gap, 2.9f, "never right on top of him");
            Assert.LessOrEqual(gap, _sequence.Settings.StartBehind + 0.1f, "never left behind");
        }

        [UnityTest]
        public IEnumerator SomethingElseEndsTheChase_ItStandsDownCleanly_AndRearms()
        {
            var player = _tomas.GetComponent<PlayerController>();
            player.WarpTo(Origin + new Vector3(3f, 0f, 0f));
            yield return null;
            yield return null;
            Assert.AreEqual(GameState.Chase, _state.CurrentState);

            _state.SetState(GameState.Playing); // a load, the debug toggle
            Assert.IsFalse(_sequence.IsRunning);
            Assert.IsFalse(_chaser.gameObject.activeSelf, "the chaser is gone");
            Assert.IsFalse(_sequence.IsDone, "not won");

            yield return null;
            yield return null;
            Assert.AreEqual(GameState.Chase, _state.CurrentState, "still on the route: it starts again");
        }

        [UnityTest]
        public IEnumerator InterruptedWhileCaught_LiftsTheScreen_AndLeavesTheGamePlayable()
        {
            var player = _tomas.GetComponent<PlayerController>();
            player.WarpTo(Origin + new Vector3(3f, 0f, 0f));
            yield return null;
            yield return null;
            player.WarpTo(new Vector3(_chaser.transform.position.x + 0.3f, Origin.y, 0f));
            yield return null;
            yield return null;
            Assert.AreEqual(GameState.GameOver, _state.CurrentState);

            _sequence.gameObject.SetActive(false); // the chase is unloaded mid-screen
            Assert.AreEqual(1, _restarts, "the caught screen is told to lift");
            Assert.AreEqual(GameState.Playing, _state.CurrentState, "never stuck in GameOver");

            yield return new WaitForSeconds(2.6f);
            Assert.AreEqual(GameState.Playing, _state.CurrentState, "the interrupted restart never comes back");
        }
    }
}

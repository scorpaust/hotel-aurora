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
    // F3-03 "Testes / PlayMode: elevador esmaga se o jogador ficar; não esmaga se sair".
    public class HotelEventsPlayModeTests
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/Characters/PFB_TomasPreview.prefab";
        private static readonly Vector3 Origin = new(800f, 0.78f, 0f);

        private GameObject _tomas = null!;
        private GameObject _liftObject = null!;
        private FearfulLiftEvent _lift = null!;
        private GameEventString _caught = null!;
        private GameEvent _restarted = null!;
        private IGameStateService _state = null!;
        private IWorldFlagsService _flags = null!;
        private string? _caughtKey;

        [SetUp]
        public void SetUp()
        {
            _caughtKey = null;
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

            if (_state.CurrentState is GameState.Chase or GameState.GameOver)
                _state.SetState(GameState.Playing);
            if (_state.CurrentState != GameState.Playing)
                _state.SetState(GameState.Playing);

            _tomas = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), Origin, Quaternion.identity);

            _liftObject = new GameObject("TestLift");
            _liftObject.SetActive(false);
            _liftObject.transform.position = Origin + new Vector3(4f, -0.78f, 0f);
            var cabin = _liftObject.AddComponent<BoxCollider2D>();
            cabin.isTrigger = true;
            cabin.size = new Vector2(2.4f, 3f);
            cabin.offset = new Vector2(0f, 1.5f);
            var restart = new GameObject("Restart").transform;
            restart.SetParent(_liftObject.transform);
            restart.position = Origin;
            _lift = _liftObject.AddComponent<FearfulLiftEvent>();
            _lift.Configure("teste_pm", cabin, null, Vector2.zero, Vector2.zero, restart);
            _caught = ScriptableObject.CreateInstance<GameEventString>();
            _caught.name = "SO_TestLiftCaught";
            _restarted = ScriptableObject.CreateInstance<GameEvent>();
            _restarted.name = "SO_TestLiftRestarted";
            _caught.Register(OnCaught);
            _lift.ConfigureCaught(_caught, _restarted, new[] { "hotel.caught.01", "hotel.caught.02" });
            _liftObject.SetActive(true);
            _flags.SetFlag(_lift.ScaredFlag, 1); // its harmless first ride already happened
        }

        [TearDown]
        public void TearDown()
        {
            _caught.Unregister(OnCaught);
            Object.Destroy(_liftObject);
            Object.Destroy(_tomas);
            Object.Destroy(_caught);
            Object.Destroy(_restarted);
            if (_state.CurrentState == GameState.GameOver)
                _state.SetState(GameState.Playing);
            _flags.SetFlag(_lift.ScaredFlag, 0);
            _flags.SetFlag(HotelCaught.TotalCaughtFlag, 0);
            _flags.SetFlag("hotel.aviso.elevador", 0);
        }

        private void OnCaught(string key) => _caughtKey = key;

        private IEnumerator StepInAndArm()
        {
            var player = _tomas.GetComponent<PlayerController>();
            player.WarpTo(_liftObject.transform.position + new Vector3(0f, 0.78f, 0f));
            yield return null;
            Assert.IsTrue(_lift.CanTrigger, "taught by its harmless ride: it may be armed");
            _lift.Trigger();
            Assert.IsTrue(_lift.IsArmed);

            var end = Time.time + 2f;
            while (!_lift.IsRunning && Time.time < end)
                yield return null;
            Assert.IsTrue(_lift.IsRunning, "starts after a second inside with the doors open");
        }

        [UnityTest]
        public IEnumerator StayingInside_Crushes_TheCaughtScreen()
        {
            yield return StepInAndArm();
            var end = Time.time + 3.2f;
            while (_state.CurrentState != GameState.GameOver && Time.time < end)
                yield return null;

            Assert.AreEqual(GameState.GameOver, _state.CurrentState, "crushed");
            Assert.IsTrue(_lift.CrushedHim);
            Assert.AreEqual("hotel.caught.01", _caughtKey);

            end = Time.time + 3f;
            while (_state.CurrentState != GameState.Playing && Time.time < end)
                yield return null;
            Assert.AreEqual(GameState.Playing, _state.CurrentState, "back to play in under 3 s");
            Assert.AreEqual(Origin.x, _tomas.transform.position.x, 0.2f, "at the restart point");
        }

        [UnityTest]
        public IEnumerator GettingOutInTime_IsNotCrushed()
        {
            yield return StepInAndArm();
            yield return new WaitForSeconds(1.2f); // still in the slow part of the closing
            _tomas.GetComponent<PlayerController>().WarpTo(Origin);

            var end = Time.time + 2f;
            while (!_lift.DoorsClosed && Time.time < end)
                yield return null;
            yield return null;
            Assert.AreEqual(GameState.Playing, _state.CurrentState, "out in time: never caught");
            Assert.IsFalse(_lift.CrushedHim);
            Assert.IsNull(_caughtKey);
        }

        [UnityTest]
        public IEnumerator FirstRide_IsAlwaysHarmless_AndTeachesIt()
        {
            _flags.SetFlag(_lift.ScaredFlag, 0);
            Assert.IsFalse(_lift.CanTrigger, "never crushes before its harmless ride");
            _lift.Ride();
            Assert.IsTrue(_lift.IsHarmlessRunning);
            var end = Time.time + 4f;
            while (_lift.IsHarmlessRunning && Time.time < end)
                yield return null;
            Assert.IsFalse(_lift.IsHarmlessRunning);
            Assert.AreEqual(1, _flags.GetFlag(_lift.ScaredFlag));
            Assert.AreEqual(GameState.Playing, _state.CurrentState);
        }
    }
}

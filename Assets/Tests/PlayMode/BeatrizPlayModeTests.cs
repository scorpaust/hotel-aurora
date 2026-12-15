#nullable enable

using System.Collections;
using Aurora.Core;
using Aurora.Gameplay;
using Aurora.Narrative;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Aurora.Tests.PlayMode
{
    // F2-02 acceptance criteria, with Tomás and Beatriz's real prefabs.
    public class BeatrizPlayModeTests : InputTestFixture
    {
        private const string TomasPath = "Assets/_Project/Prefabs/Characters/PFB_TomasPreview.prefab";
        private const string BeatrizPath = "Assets/_Project/Prefabs/Characters/PFB_Beatriz.prefab";
        private const string PassageFlag = "test.f2_02.passage";
        private const string OnceFlag = "test.f2_02.once";

        private Keyboard _keyboard = null!;
        private TestInputScope? _inputScope;
        private IGameStateService _gameState = null!;
        private IWorldFlagsService _flags = null!;
        private AmbientLineQueue _queue = null!;
        private DialogueRunner _runner = null!;
        private PlayerController _tomas = null!;
        private BeatrizController _beatriz = null!;
        private GameObject _props = null!;

        private sealed class OneRoom : IRoomLocator
        {
            public string FindRoomId(Vector2 point) => "Test";
        }

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _inputScope = TestInputScope.Push();

            _gameState = Services.Get<IGameStateService>();
            if (_gameState.CurrentState != GameState.Playing)
                _gameState.SetState(GameState.Playing);
            _inputScope.Service.SetContext(InputContext.Gameplay);

            _flags = Services.Get<IWorldFlagsService>();
            foreach (var key in new[] { PassageFlag, OnceFlag, BeatrizController.FirstLightFlag })
                _flags.SetFlag(key, 0);
            _queue = new AmbientLineQueue();
            Services.Register(_queue);
            _runner = new DialogueRunner();
            Services.Register(_runner);
            Services.Register<IRoomLocator>(new OneRoom());

            _props = new GameObject("TestProps");
            _tomas = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(TomasPath)).GetComponent<PlayerController>();
            _beatriz = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BeatrizPath)).GetComponent<BeatrizController>();
            _beatriz.transform.position = _tomas.transform.position + Vector3.left;
        }

        public override void TearDown()
        {
            if (_gameState.CurrentState != GameState.Playing)
                _gameState.SetState(GameState.Playing);
            Object.Destroy(_beatriz.gameObject);
            Object.Destroy(_tomas.gameObject);
            Object.Destroy(_props);
            _inputScope?.Dispose();
            base.TearDown();
        }

        private static IEnumerator Wait(float seconds)
        {
            var end = Time.time + seconds;
            while (Time.time < end)
                yield return null;
        }

        private IEnumerator Tap(Key key)
        {
            Press(_keyboard[key]);
            yield return null;
            Release(_keyboard[key]);
            yield return null;
        }

        private float DistanceToTomas => Vector2.Distance(_beatriz.transform.position, _tomas.transform.position);

        private HintPoint MakeHint(float x, int priority, string key)
        {
            var go = new GameObject("Hint");
            go.transform.SetParent(_props.transform);
            go.transform.position = _tomas.transform.position + new Vector3(x, 0.3f);
            var hint = go.AddComponent<HintPoint>();
            hint.Configure(priority, key, key + ".clara");
            return hint;
        }

        [UnityTest]
        public IEnumerator Follows_AndIsThereAfterARoomChange()
        {
            Press(_keyboard.dKey);
            yield return Wait(1.5f);
            Release(_keyboard.dKey);
            yield return Wait(1f);
            Assert.Less(DistanceToTomas, 0.8f);

            _tomas.WarpTo(_tomas.transform.position + new Vector3(60f, 5f));
            yield return Wait(0.3f);
            Assert.Less(DistanceToTomas, 0.8f, "teleports instead of crossing the hotel");
        }

        [UnityTest]
        public IEnumerator CallBeatriz_GoesToTheHint_Speaks_AndRespectsTheCooldown()
        {
            MakeHint(1f, 1, "test.low");
            var best = MakeHint(-1.5f, 5, "test.best");

            yield return Tap(Key.R);
            Assert.AreEqual(BeatrizController.Activity.ShowingHint, _beatriz.CurrentActivity);
            yield return Wait(2.6f);
            Assert.Less(Vector2.Distance(_beatriz.transform.position, best.transform.position), 0.8f);
            Assert.AreEqual("test.best", _queue.Current!.Value.LineKey);

            yield return Wait(4.5f);
            Assert.AreEqual(BeatrizController.Activity.Following, _beatriz.CurrentActivity);
            yield return Tap(Key.R);
            Assert.AreEqual(BeatrizController.Activity.Following, _beatriz.CurrentActivity, "still cooling down");
        }

        [UnityTest]
        public IEnumerator FarHint_SheLeadsInsteadOfLeavingTheScreen()
        {
            MakeHint(-12f, 1, "test.far");
            yield return Tap(Key.R);
            yield return Wait(2.7f);

            var ahead = _tomas.transform.position.x - _beatriz.transform.position.x;
            Assert.That(ahead, Is.InRange(1.5f, 2.5f), "ahead of him, towards the hint, in sight");
            Assert.AreEqual("test.far", _queue.Current!.Value.LineKey);

            _tomas.WarpTo(_tomas.transform.position + new Vector3(-4f, 0f));
            yield return Wait(1.5f);
            Assert.Greater(_tomas.transform.position.x - _beatriz.transform.position.x, 1.5f, "keeps ahead as he follows");
        }

        [UnityTest]
        public IEnumerator GhostPassage_OpensFromTheOtherSide()
        {
            var go = new GameObject("Passage");
            go.transform.SetParent(_props.transform);
            go.transform.position = _tomas.transform.position + new Vector3(0.5f, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(0.5f, 1f);
            var exit = new GameObject("Exit").transform;
            exit.SetParent(go.transform);
            exit.localPosition = new Vector3(1.5f, 0f);
            var passage = go.AddComponent<GhostPassage>();
            passage.Configure(exit, PassageFlag);
            var opened = 0;
            passage.OnOpened.AddListener(() => opened++);

            yield return Wait(0.3f); // PlayerInteractor re-targets at 10 Hz
            yield return Tap(Key.E);
            Assert.AreEqual(BeatrizController.Activity.EnteringPassage, _beatriz.CurrentActivity);
            Assert.AreEqual(0, _flags.GetFlag(PassageFlag));

            yield return Wait(4f);
            Assert.AreEqual(1, _flags.GetFlag(PassageFlag));
            Assert.AreEqual(1, opened);
            Assert.AreEqual(BeatrizController.Activity.Following, _beatriz.CurrentActivity);
            Assert.IsFalse(passage.CanInteract(new InteractionContext(_tomas.gameObject)), "already open");
        }

        // Only what a player can do: turn to her and hold the focus. Nobody moves her by hand.
        [UnityTest]
        public IEnumerator TurningToHer_AndFocusing_LightsHer_AndTheFirstTimeIsRecorded()
        {
            var mouse = InputSystem.AddDevice<Mouse>();
            yield return Wait(0.8f);
            Assert.Less(_beatriz.transform.position.x, _tomas.transform.position.x, "starts behind him");

            yield return Tap(Key.F);
            Press(_keyboard.aKey);
            yield return Wait(0.1f);
            Release(_keyboard.aKey);
            Assert.IsFalse(_tomas.FacingRight);
            yield return Wait(1f);
            Assert.Less(_beatriz.transform.position.x, _tomas.transform.position.x, "does not run to the other side");
            Assert.IsFalse(_beatriz.IsHuman, "the plain light is not enough");

            Press(mouse.rightButton);
            var end = Time.time + 2f;
            while (Time.time < end && !_beatriz.IsHuman)
                yield return null;

            Assert.IsTrue(_beatriz.IsHuman);
            Assert.AreEqual(1, _flags.GetFlag(BeatrizController.FirstLightFlag));
            Assert.IsTrue(_runner.IsRunning, "the first time is a short scene");
        }

        [UnityTest]
        public IEnumerator WalkingOff_SheGoesBackBehindHim()
        {
            yield return Wait(0.5f);
            Press(_keyboard.aKey);
            yield return Wait(1.5f);
            Release(_keyboard.aKey);
            yield return Wait(0.8f);
            Assert.Greater(_beatriz.transform.position.x, _tomas.transform.position.x);
        }

        [UnityTest]
        public IEnumerator TurningRound_SheLeavesTheBeamWithinHalfASecond()
        {
            yield return Wait(0.8f);
            yield return Tap(Key.F);
            var lantern = _tomas.GetComponent<LanternController>();
            Assert.IsTrue(lantern.IsLit);

            var longest = 0f;
            for (var turn = 0; turn < 4; turn++)
            {
                var key = turn % 2 == 0 ? _keyboard.aKey : _keyboard.dKey;
                Press(key);
                yield return Wait(0.15f);
                Release(key);
                var end = Time.time + 1.2f;
                while (Time.time < end)
                {
                    longest = Mathf.Max(longest, _beatriz.SecondsInBeam);
                    yield return null;
                }
            }

            Assert.Less(longest, 0.5f);
        }

        [UnityTest]
        public IEnumerator Trigger_KeepsQuietInAChase_AndIsSaidLater_Once()
        {
            var go = new GameObject("Trigger");
            go.transform.SetParent(_props.transform);
            go.transform.position = _tomas.transform.position + new Vector3(30f, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(1f, 2f);
            go.AddComponent<BeatrizTrigger>().Configure("test.joke", OnceFlag);
            yield return null;
            var home = _tomas.transform.position;

            _gameState.SetState(GameState.Chase);
            _tomas.WarpTo(go.transform.position);
            yield return Wait(0.2f);
            Assert.IsNull(_queue.Current);
            Assert.AreEqual(0, _flags.GetFlag(OnceFlag));
            Assert.IsTrue(_beatriz.Say("test.warning", isWarning: true), "warnings are allowed");
            _queue.Clear();

            _tomas.WarpTo(home);
            yield return Wait(0.2f);
            _gameState.SetState(GameState.Playing);
            _tomas.WarpTo(go.transform.position);
            yield return Wait(0.2f);
            Assert.AreEqual("test.joke", _queue.Current!.Value.LineKey);
            Assert.AreEqual(1, _flags.GetFlag(OnceFlag));
        }
    }
}

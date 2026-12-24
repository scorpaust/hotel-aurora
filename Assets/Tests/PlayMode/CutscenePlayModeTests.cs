#nullable enable

using System.Collections;
using System.Collections.Generic;
using Aurora.Core;
using Aurora.Gameplay;
using Aurora.Narrative;
using Aurora.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.TestTools;
using UnityEngine.Timeline;
using UnityEngine.UIElements;

namespace Aurora.Tests.PlayMode
{
    // F4-04: a small Timeline (two clips and two signals, one of them at the very end) watched, skipped,
    // interrupted, and started by a zone and by a conversation. Whatever happens, control comes back.
    public class CutscenePlayModeTests : InputTestFixture
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/Characters/PFB_TomasPreview.prefab";
        private const float Length = 1.2f;

        private Keyboard _keyboard = null!;
        private Gamepad _gamepad = null!;
        private TestInputScope? _inputScope;
        private IGameStateService _state = null!;
        private IWorldFlagsService _flags = null!;
        private CutscenePlayer _player = null!;
        private CutsceneDefinition _definition = null!;
        private TimelineAsset _timeline = null!;
        private CutsceneStage _stage = null!;
        private GameObject _set = null!;
        private readonly List<string> _heard = new();
        private readonly List<Object> _made = new();

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            _inputScope = TestInputScope.Push();
            _state = Services.Get<IGameStateService>();
            if (_state.CurrentState != GameState.Playing)
                _state.SetState(GameState.Playing);
            _inputScope.Service.SetContext(InputContext.Gameplay);
            _flags = Services.Get<IWorldFlagsService>();
            _heard.Clear();

            _player = Make<CutscenePlayer>("TestCutscenePlayer");
            Services.Register(_player);
            _timeline = MakeTimeline();
            _definition = Keep(ScriptableObject.CreateInstance<CutsceneDefinition>());
            _definition.Configure("teste_f4_04", _timeline, playsOnce: true);
            _flags.SetFlag(_definition.SeenFlag, 0);
            MakeStage();
        }

        public override void TearDown()
        {
            if (_state.CurrentState is GameState.Cutscene or GameState.Dialogue)
                _state.SetState(GameState.Playing);
            _flags.SetFlag(_definition.SeenFlag, 0);
            Services.Unregister(_player);
            foreach (var made in _made)
                Object.Destroy(made);
            _made.Clear();
            _inputScope?.Dispose();
            base.TearDown();
        }

        private T Keep<T>(T made) where T : Object
        {
            _made.Add(made);
            return made;
        }

        private T Make<T>(string name) where T : Component => Keep(new GameObject(name)).AddComponent<T>();

        private TimelineAsset MakeTimeline()
        {
            var timeline = Keep(ScriptableObject.CreateInstance<TimelineAsset>());
            timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
            timeline.fixedDuration = Length;
            var line = timeline.CreateTrack<CutsceneSubtitleTrack>("Lines").CreateClip<CutsceneSubtitleClip>();
            line.start = 0.1;
            line.duration = 0.8;
            ((CutsceneSubtitleClip)line.asset).LineKey = "ui.cutscene.skip";
            ((CutsceneSubtitleClip)line.asset).SpeakerId = "beatriz";
            var fade = timeline.CreateTrack<CutsceneFadeTrack>("Fade").CreateClip<CutsceneFadeClip>();
            fade.start = 0.9;
            fade.duration = 0.3;

            var signals = timeline.CreateTrack<SignalTrack>("Signals");
            foreach (var (name, time) in new[] { ("middle", 0.5), ("end", (double)Length) })
            {
                var emitter = signals.CreateMarker<SignalEmitter>(time);
                emitter.asset = Keep(ScriptableObject.CreateInstance<SignalAsset>());
                emitter.asset.name = name;
            }

            return timeline;
        }

        private void MakeStage()
        {
            var go = Keep(new GameObject("TestStage"));
            go.SetActive(false);
            _stage = go.AddComponent<CutsceneStage>();
            _set = new GameObject("Set");
            _set.transform.SetParent(go.transform);
            _stage.Configure(_definition, _set);

            var receiver = Keep(new GameObject("TestReceiver")).AddComponent<SignalReceiver>();
            var director = go.GetComponent<PlayableDirector>();
            foreach (var track in _timeline.GetOutputTracks())
            {
                if (track is not SignalTrack)
                    continue;
                director.SetGenericBinding(track, receiver);
                foreach (var marker in track.GetMarkers())
                {
                    var signal = ((SignalEmitter)marker).asset;
                    var reaction = new UnityEvent();
                    reaction.AddListener(() => _heard.Add(signal.name));
                    receiver.AddReaction(signal, reaction);
                }
            }

            go.SetActive(true);
        }

        private static IEnumerator Until(System.Func<bool> done, float seconds, string what)
        {
            var start = Time.realtimeSinceStartup;
            while (!done())
            {
                Assert.Less(Time.realtimeSinceStartup - start, seconds, what);
                yield return null;
            }
        }

        private IEnumerator UntilOnStage() => Until(() => _set.activeSelf, 2f, "the set never appeared");
        private IEnumerator UntilOver() => Until(() => !_player.IsPlaying, 4f, "the scene never ended");

        private void AssertOver()
        {
            Assert.AreEqual(GameState.Playing, _state.CurrentState);
            Assert.IsFalse(_set.activeSelf);
            Assert.AreEqual(new[] { "middle", "end" }, _heard.ToArray(), "every signal once, in order");
            Assert.AreEqual(1, _flags.GetFlag(_definition.SeenFlag));
        }

        [UnityTest]
        public IEnumerator Watched_ShowsTheLine_DeliversEverySignalOnce_AndGivesControlBack()
        {
            Assert.IsTrue(_player.Play(_definition));
            Assert.AreEqual(GameState.Cutscene, _state.CurrentState);
            yield return UntilOnStage();
            yield return Until(() => _player.SubtitleKey == "ui.cutscene.skip", 2f, "no subtitle");
            yield return UntilOver();
            AssertOver();
            Assert.Greater(_player.Black, 0f, "ends behind the curtain");
            yield return Until(() => _player.Black <= 0f, 2f, "the curtain stayed down");
        }

        [UnityTest]
        public IEnumerator Skipped_WithTheGamepad_HasTheSameEffects()
        {
            _player.Play(_definition);
            yield return UntilOnStage();
            Press(_gamepad.buttonSouth);
            // Slower than the scene, so that the skip ends it and not its own length.
            _stage.Director.playableGraph.GetRootPlayable(0).SetSpeed(0.05);
            yield return null;
            Assert.Greater(_player.SkipProgress, 0f);
            yield return Until(() => !_player.IsPlaying, 2f, "holding did not skip");
            Release(_gamepad.buttonSouth);
            AssertOver();
        }

        [UnityTest]
        public IEnumerator Skipped_AfterASignalWasDelivered_DoesNotRepeatIt()
        {
            _player.Play(_definition);
            yield return Until(() => _heard.Count == 1, 3f, "the first signal never came");
            _stage.Director.playableGraph.GetRootPlayable(0).SetSpeed(0.05);
            Press(_keyboard.spaceKey);
            yield return UntilOver();
            Release(_keyboard.spaceKey);
            AssertOver();
        }

        [UnityTest]
        public IEnumerator DuringTheScene_TomasDoesNotMove_AndNothingElseAnswers()
        {
            var tomas = Keep(Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)));
            tomas.GetComponent<Rigidbody2D>().gravityScale = 0f;
            yield return null;
            _player.Play(_definition);
            yield return UntilOnStage();
            var x = tomas.transform.position.x;
            Press(_keyboard.dKey);
            Press(_keyboard.eKey);
            Press(_keyboard.pKey);
            yield return null;
            var input = _inputScope!.Service;
            Assert.IsFalse(input.Gameplay.Move.enabled || input.Gameplay.Interact.enabled || input.Gameplay.Pause.enabled);
            Assert.IsTrue(input.Cutscene.Skip.enabled);
            yield return Until(() => _player.Elapsed > 0.4f, 2f, "stuck");
            Assert.AreEqual(x, tomas.transform.position.x, 0.01f);
            Assert.AreEqual(GameState.Cutscene, _state.CurrentState);
            Release(_keyboard.dKey);
            Release(_keyboard.eKey);
            Release(_keyboard.pKey);
            yield return UntilOver();
        }

        [UnityTest]
        public IEnumerator Seen_OrWithoutATimeline_WarnsAndDoesNotHoldThePlayer()
        {
            _flags.SetFlag(_definition.SeenFlag, 1);
            LogAssert.Expect(LogType.Warning, "[CutscenePlayer] 'teste_f4_04' not played: already seen.");
            Assert.IsFalse(_player.Play(_definition));
            LogAssert.Expect(LogType.Warning, "[CutscenePlayer] 'null' not played: no definition.");
            Assert.IsFalse(_player.Play(null));
            Assert.AreEqual(GameState.Playing, _state.CurrentState);
            Assert.IsTrue(_player.Play(_definition, again: true));
            yield return UntilOver();
            Assert.AreEqual(GameState.Playing, _state.CurrentState);
        }

        [UnityTest]
        public IEnumerator TakenOutOfTheScene_ItIsDroppedWithoutEffects_AndCanPlayAgain()
        {
            _player.Play(_definition);
            yield return UntilOnStage();
            _state.SetState(GameState.Playing); // what a load or the menu does
            Assert.IsFalse(_player.IsPlaying);
            Assert.IsFalse(_set.activeSelf);
            Assert.IsEmpty(_heard);
            Assert.AreEqual(0, _flags.GetFlag(_definition.SeenFlag));
            Assert.IsTrue(_player.Play(_definition));
            yield return UntilOver();
            AssertOver();
        }

        [UnityTest]
        public IEnumerator ItsStageDisappears_ControlComesBack()
        {
            _player.Play(_definition);
            yield return UntilOnStage();
            Object.Destroy(_stage.gameObject);
            yield return Until(() => _state.CurrentState == GameState.Playing, 1f, "stuck in a scene that is gone");
            Assert.IsFalse(_player.IsPlaying);
        }

        [UnityTest]
        public IEnumerator AskedForWithAnotherCopyOfTheAssets_ItStillHasItsEffects()
        {
            // What a build does: a conversation in another bundle carries its own definition and Timeline.
            var copy = Keep(ScriptableObject.CreateInstance<CutsceneDefinition>());
            copy.Configure(_definition.Id, MakeTimeline(), playsOnce: true);
            Assert.IsTrue(_player.Play(copy));
            yield return UntilOver();
            AssertOver();
        }

        [Test]
        public void WithoutItsStage_ItWarns_AndIsNotSpent()
        {
            _stage.gameObject.SetActive(false);
            LogAssert.Expect(LogType.Warning, "[CutscenePlayer] 'teste_f4_04' not played: its stage is not in any loaded scene.");
            Assert.IsFalse(_player.Play(_definition));
            Assert.AreEqual(GameState.Playing, _state.CurrentState);
            Assert.AreEqual(0, _flags.GetFlag(_definition.SeenFlag));
        }

        [UnityTest]
        public IEnumerator WhatFollows_StartsWithTheGameBackInPlaying()
        {
            var stateThen = GameState.Boot;
            _stage.OnEnded.AddListener(() => stateThen = _state.CurrentState);
            _player.Play(_definition);
            yield return UntilOver();
            Assert.AreEqual(GameState.Playing, stateThen);
        }

        [UnityTest]
        public IEnumerator Replayed_FromTheDebugMenu_ItIsNotSpent()
        {
            Assert.IsTrue(_player.Play(_definition, again: true));
            yield return UntilOver();
            Assert.AreEqual(0, _flags.GetFlag(_definition.SeenFlag), "the zone must still play it");
        }

        [UnityTest]
        public IEnumerator Zone_StartsItOnce()
        {
            var tomas = Keep(Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)));
            tomas.GetComponent<Rigidbody2D>().gravityScale = 0f;
            var zone = Keep(new GameObject("TestZone"));
            zone.transform.position = tomas.transform.position;
            var box = zone.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = Vector2.one * 3f;
            zone.AddComponent<CutsceneTrigger>().Configure(_definition);
            yield return Until(() => _player.IsPlaying, 2f, "the zone did nothing");
            yield return UntilOver();
            for (var i = 0; i < 10; i++)
                yield return new WaitForFixedUpdate();
            Assert.IsFalse(_player.IsPlaying, "still standing there: not again");
        }

        [UnityTest]
        public IEnumerator Conversation_StartsItWhenItEnds()
        {
            var runner = new DialogueRunner();
            Services.Register(runner);
            var node = new DialogueNode { Id = "a", SpeakerId = "beatriz", LineKey = "ui.cutscene.skip", NextId = DialogueGraph.End };
            node.Effects.Add(new DialogueEffect { Type = DialogueEffectType.StartTimeline, Cutscene = _definition });
            var graph = Keep(ScriptableObject.CreateInstance<DialogueGraph>());
            graph.Configure("teste.cena", new[] { node });
            Assert.IsTrue(runner.Start(graph));
            Assert.IsFalse(_player.IsPlaying, "not over the conversation");
            runner.Advance();
            Assert.IsTrue(_player.IsPlaying);
            yield return UntilOver();
            AssertOver();
        }

        [UnityTest]
        public IEnumerator Panel_DrawsTheLineAndTheWayToSkip()
        {
            var go = Keep(new GameObject("TestCutscenePanel"));
            go.SetActive(false);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Project/UI/SO_DialoguePanelSettings.asset");
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_Project/UI/Cutscene/UXML_Cutscene.uxml");
            var panel = go.AddComponent<CutscenePanel>();
            var so = new SerializedObject(panel);
            so.FindProperty("_speakers").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<SpeakerCatalog>("Assets/_Project/Data/Narrative/SO_SpeakerCatalog.asset");
            so.ApplyModifiedPropertiesWithoutUndo();
            go.SetActive(true);
            _player.Play(_definition);
            yield return Until(() => panel.Subtitle.Length > 0, 3f, "no line on screen");
            Assert.AreEqual("Beatriz", panel.Speaker);
            Assert.IsTrue(panel.ShowsSkip);
            yield return UntilOver();
            yield return null;
            Assert.IsEmpty(panel.Subtitle);
            Assert.IsFalse(panel.ShowsSkip);
        }
    }
}

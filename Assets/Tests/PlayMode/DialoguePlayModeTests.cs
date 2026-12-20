#nullable enable

using System.Collections;
using Aurora.Core;
using Aurora.Gameplay;
using Aurora.Narrative;
using Aurora.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Aurora.Tests.PlayMode
{
    // F2-01 "Testes": the sandbox conversation from start to finish with only a gamepad, and a
    // balloon that leaves Tomás free to move.
    public class DialoguePlayModeTests : InputTestFixture
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/Characters/PFB_TomasPreview.prefab";
        private const string GraphPath = "Assets/_Project/Data/Narrative/SO_DialogueGraph_Example.asset";
        private const string CatalogPath = "Assets/_Project/Data/Narrative/SO_SpeakerCatalog.asset";
        private const string ToneFlag = "sandbox.f2_01.tom";

        private Gamepad _gamepad = null!;
        private TestInputScope? _inputScope;
        private IGameStateService _gameState = null!;
        private IWorldFlagsService _flags = null!;
        private DialogueRunner _runner = null!;
        private AmbientLineQueue _queue = null!;
        private GameObject _tomas = null!;
        private GameObject _talk = null!;
        private GameObject _dialogueObject = null!;
        private GameObject _bubbleObject = null!;
        private DialoguePanel _dialogue = null!;
        private AmbientBubblePanel _bubble = null!;

        public override void Setup()
        {
            base.Setup();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            _inputScope = TestInputScope.Push();

            _gameState = Services.Get<IGameStateService>();
            if (_gameState.CurrentState != GameState.Playing)
                _gameState.SetState(GameState.Playing);
            _inputScope.Service.SetContext(InputContext.Gameplay);

            _flags = Services.Get<IWorldFlagsService>();
            _flags.SetFlag(ToneFlag, 0);
            _runner = new DialogueRunner();
            Services.Register(_runner);
            _queue = new AmbientLineQueue();
            Services.Register(_queue);

            _dialogueObject = MakeDocument("Assets/_Project/UI/SO_DialoguePanelSettings.asset", "Assets/_Project/UI/Dialogue/UXML_Dialogue.uxml");
            _dialogue = _dialogueObject.AddComponent<DialoguePanel>();
            var so = new SerializedObject(_dialogue);
            so.FindProperty("_speakers").objectReferenceValue = AssetDatabase.LoadAssetAtPath<SpeakerCatalog>(CatalogPath);
            so.ApplyModifiedPropertiesWithoutUndo();
            _dialogueObject.SetActive(true);

            _bubbleObject = MakeDocument("Assets/_Project/UI/SO_HUDPanelSettings.asset", "Assets/_Project/UI/Dialogue/UXML_AmbientBubble.uxml");
            _bubble = _bubbleObject.AddComponent<AmbientBubblePanel>();
            _bubbleObject.SetActive(true);

            _tomas = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
            _talk = new GameObject("TestTalk");
            _talk.transform.position = _tomas.transform.position + new Vector3(0.5f, 0f, 0f);
            var box = _talk.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(0.5f, 1.6f);
            _talk.AddComponent<DialogueTrigger>().Configure(AssetDatabase.LoadAssetAtPath<DialogueGraph>(GraphPath));
        }

        public override void TearDown()
        {
            if (_gameState.CurrentState == GameState.Dialogue)
                _gameState.SetState(GameState.Playing);
            Object.Destroy(_talk);
            Object.Destroy(_tomas);
            Object.Destroy(_dialogueObject);
            Object.Destroy(_bubbleObject);
            _inputScope?.Dispose();
            base.TearDown();
        }

        private static GameObject MakeDocument(string settingsPath, string uxmlPath)
        {
            var go = new GameObject("TestDocument");
            go.SetActive(false);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(settingsPath);
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(uxmlPath);
            return go;
        }

        private static IEnumerator Wait(float seconds)
        {
            var start = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - start < seconds)
                yield return null;
        }

        private IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        /// <summary>One press finishes the typing, the next one moves on.</summary>
        private IEnumerator ReadLine(string expectedNode)
        {
            Assert.AreEqual(expectedNode, _runner.Session!.Current!.Id);
            Assert.IsTrue(_dialogue.IsTyping, "every line is typed out");
            yield return Tap(_gamepad.buttonSouth);
            Assert.IsFalse(_dialogue.IsTyping, "the first press completes the line");
            Assert.AreEqual(expectedNode, _runner.Session!.Current!.Id);
            yield return Tap(_gamepad.buttonSouth);
        }

        private IEnumerator StartTalking()
        {
            yield return Wait(0.25f); // PlayerInteractor re-targets at 10 Hz
            yield return Tap(_gamepad.buttonSouth);
            Assert.AreEqual(GameState.Dialogue, _gameState.CurrentState);
            Assert.IsTrue(_dialogue.IsVisible);
        }

        [UnityTest]
        public IEnumerator FullConversation_WithOnlyAGamepad_TheChoiceChangesALaterLine()
        {
            yield return StartTalking();
            yield return ReadLine("ola");
            yield return ReadLine("quem");

            yield return Tap(_gamepad.buttonSouth); // completes the question
            Assert.AreEqual(2, _runner.Session!.Choices.Count);
            Assert.AreEqual(0, _dialogue.SelectedChoice);
            yield return Tap(_gamepad.dpad.down);
            Assert.AreEqual(1, _dialogue.SelectedChoice);
            yield return Tap(_gamepad.buttonSouth);

            Assert.AreEqual(2, _flags.GetFlag(ToneFlag));
            yield return ReadLine("curta");
            yield return ReadLine("continuar");
            yield return ReadLine("fim_curta"); // "fim_verdade" was skipped

            Assert.IsFalse(_runner.IsRunning);
            Assert.IsFalse(_dialogue.IsVisible);
            Assert.AreEqual(GameState.Playing, _gameState.CurrentState, "the closing press must not start it again");
        }

        [UnityTest]
        public IEnumerator ChangingLanguage_MidConversation_KeepsTheLineAndTheChoice()
        {
            yield return SwitchTo("pt-PT");
            yield return StartTalking();
            yield return ReadLine("ola");
            yield return ReadLine("quem");
            yield return Tap(_gamepad.buttonSouth); // completes the question
            yield return Tap(_gamepad.dpad.down);
            Assert.AreEqual("Que observador. Queres a verdade, ou a resposta curta?", _dialogue.LineText);

            yield return SwitchTo("en");

            Assert.AreEqual("How observant. Do you want the truth, or the short answer?", _dialogue.LineText);
            Assert.IsFalse(_dialogue.IsTyping, "what was already read is not typed again");
            Assert.AreEqual(1, _dialogue.SelectedChoice);
            Assert.AreEqual("The short one.", _dialogueObject.GetComponent<UIDocument>().rootVisualElement.Q<Label>("choice-1").text);

            yield return Tap(_gamepad.buttonSouth);
            Assert.AreEqual(2, _flags.GetFlag(ToneFlag), "the choice still works");
        }

        private static IEnumerator SwitchTo(string code)
        {
            UiText.Service.Start(code); // not SetLocaleAsync: that would save it in the real settings
            while (!UiText.Service.IsReady)
                yield return null;
            Assert.AreEqual(code, UiText.Service.LocaleCode);
        }

        [UnityTest]
        public IEnumerator HoldingSkip_GoesToTheChoice()
        {
            yield return StartTalking();

            Press(_gamepad.buttonEast);
            yield return Wait(1.2f);
            Release(_gamepad.buttonEast);
            yield return null;

            Assert.AreEqual("pergunta", _runner.Session!.Current!.Id);
        }

        [UnityTest]
        public IEnumerator Balloon_DoesNotBlockMovement()
        {
            _talk.SetActive(false);
            yield return null;
            _queue.Enqueue(new AmbientLine("tomas", "ambiente.teste.beatriz", 0, 3f));
            yield return null;
            Assert.IsTrue(_bubble.IsVisible);
            Assert.AreEqual(GameState.Playing, _gameState.CurrentState);

            var startX = _tomas.transform.position.x;
            Set(_gamepad.leftStick, Vector2.right);
            yield return Wait(0.5f);

            Assert.Greater(_tomas.transform.position.x, startX + 0.2f);
            Assert.IsTrue(_bubble.IsVisible);
        }
    }
}

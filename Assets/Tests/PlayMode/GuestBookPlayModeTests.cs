#nullable enable

using System.Collections;
using System.Linq;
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
    // F2-03 acceptance: three fragments play the scene and nothing is lost; the book with only a gamepad.
    public class GuestBookPlayModeTests : InputTestFixture
    {
        private const string TomasPath = "Assets/_Project/Prefabs/Characters/PFB_TomasPreview.prefab";
        private const string CatalogPath = "Assets/_Project/Data/SO_GuestBookCatalog.asset";

        private Gamepad _gamepad = null!;
        private TestInputScope? _inputScope;
        private IGameStateService _gameState = null!;
        private IWorldFlagsService _flags = null!;
        private PlayerController _tomas = null!;
        private GameObject _props = null!;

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
            _flags.ReplaceAll(new System.Collections.Generic.Dictionary<string, int>());
            Services.Register(new MemoryJournal(_flags));
            Services.Register<IInventoryService>(new Inventory());
            _props = new GameObject("TestProps");
            _tomas = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(TomasPath)).GetComponent<PlayerController>();
        }

        public override void TearDown()
        {
            Object.Destroy(_props);
            Object.Destroy(_tomas.gameObject);
            if (_gameState.CurrentState != GameState.Playing)
                _gameState.SetState(GameState.Playing);
            _inputScope?.Dispose();
            base.TearDown();
        }

        private static IEnumerator Wait(float seconds)
        {
            var end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
                yield return null;
        }

        private IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        private GameObject Child(string name, Vector3 position, Transform? parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : _props.transform);
            go.transform.position = position;
            return go;
        }

        [UnityTest]
        public IEnumerator ThreeFragments_PlayTheScene_AndTheExitGivesThePresentBack()
        {
            var memory = ScriptableObject.CreateInstance<MemoryDefinition>();
            memory.Configure("pm", "test", MemoryKind.Tomas, "t", new MemoryFragment[3]);
            var home = _tomas.transform.position;

            var sceneGo = new GameObject("Scene");
            sceneGo.SetActive(false);
            sceneGo.transform.SetParent(_props.transform);
            var past = Child("Past", home + Vector3.right * 20f, sceneGo.transform);
            var entry = Child("Entry", home + Vector3.right * 20f, past.transform);
            var exitGo = Child("Exit", home + Vector3.right * 22f, past.transform);
            var exit = exitGo.AddComponent<BoxCollider2D>();
            exit.isTrigger = true;
            exit.size = new Vector2(0.6f, 2f);
            var scene = sceneGo.AddComponent<MemoryScene>();
            scene.Configure(memory, past, entry.transform, exit, null, null);
            sceneGo.SetActive(true);

            // The first one by hand, the others straight into the journal.
            var pickUpGo = Child("Fragment", home + Vector3.right * 0.5f);
            var box = pickUpGo.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            pickUpGo.AddComponent<MemoryFragmentPickUp>().Configure(memory, 0);
            yield return Wait(0.3f);
            yield return Tap(_gamepad.buttonSouth);
            Assert.AreEqual(1, _flags.GetFlag(memory.FragmentFlag(0)));
            Assert.IsFalse(box.enabled, "gone from the world");
            Services.Get<MemoryJournal>().Recover(memory, 1);
            _flags.SetFlag("test.unrelated", 7);
            Services.Get<MemoryJournal>().Recover(memory, 2);

            yield return Wait(4.2f);
            Assert.IsTrue(scene.IsPlaying);
            Assert.IsTrue(past.activeSelf);
            Assert.AreEqual(GameState.Playing, _gameState.CurrentState, "he can walk about");
            Assert.Less(Vector2.Distance(_tomas.transform.position, entry.transform.position), 0.1f);
            Assert.AreEqual(0, _flags.GetFlag(memory.SeenFlag));

            Set(_gamepad.leftStick, Vector2.right);
            var end = Time.realtimeSinceStartup + 6f;
            while (Time.realtimeSinceStartup < end && _gameState.CurrentState == GameState.Playing)
                yield return null;
            Set(_gamepad.leftStick, Vector2.zero);
            // The fades run on game time: a slow frame in the Editor must not decide this.
            end = Time.realtimeSinceStartup + 8f;
            while (Time.realtimeSinceStartup < end && (scene.IsPlaying || _gameState.CurrentState != GameState.Playing))
                yield return null;

            Assert.IsFalse(scene.IsPlaying);
            Assert.IsFalse(past.activeSelf);
            Assert.AreEqual(GameState.Playing, _gameState.CurrentState);
            Assert.AreEqual(home.x, _tomas.transform.position.x, 0.2f, "back where he stood");
            Assert.AreEqual(1, _flags.GetFlag(memory.SeenFlag));
            Assert.AreEqual(7, _flags.GetFlag("test.unrelated"));

            yield return Wait(3.6f);
            Assert.IsFalse(scene.IsPlaying, "only once");
        }

        private GuestBookScreen MakeBook()
        {
            var go = new GameObject("Book");
            go.SetActive(false);
            go.transform.SetParent(_props.transform);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Project/UI/SO_OverlayPanelSettings.asset");
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_Project/UI/GuestBook/UXML_GuestBook.uxml");
            var book = go.AddComponent<GuestBookScreen>();
            var so = new SerializedObject(book);
            so.FindProperty("_catalog").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GuestBookCatalog>(CatalogPath);
            so.ApplyModifiedPropertiesWithoutUndo();
            go.SetActive(true);
            return book;
        }

        [UnityTest]
        public IEnumerator Book_FromTheBackpack_WithOnlyAGamepad()
        {
            var backpackGo = new GameObject("Backpack");
            backpackGo.SetActive(false);
            backpackGo.transform.SetParent(_props.transform);
            var document = backpackGo.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Project/UI/SO_OverlayPanelSettings.asset");
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_Project/UI/Backpack/UXML_Backpack.uxml");
            var backpack = backpackGo.AddComponent<BackpackScreen>();
            backpackGo.SetActive(true);
            var book = MakeBook();

            _flags.SetFlag("memoria.teste.fragmento2", 1);
            _flags.SetFlag(RoomFlags.Visited("RoomA"), 1);
            yield return null;

            yield return Tap(_gamepad.selectButton);
            Assert.IsTrue(backpack.IsVisible);
            yield return Tap(_gamepad.rightShoulder);
            Assert.IsFalse(backpack.IsVisible);
            Assert.IsTrue(book.IsVisible);
            Assert.AreEqual(GameState.Paused, _gameState.CurrentState);
            Assert.AreEqual(GuestBookScreen.Tab.Memories, book.CurrentTab);
            CollectionAssert.AreEqual(new[] { false, true, false }, book.Pages.Select(p => p.IsUnlocked));

            yield return Tap(_gamepad.dpad.right);
            Assert.AreEqual(1, book.SelectedIndex);
            Assert.AreEqual(UiText.Get("memoria.tomas.2.titulo"), book.TitleText);

            yield return Tap(_gamepad.rightShoulder);
            Assert.AreEqual(GuestBookScreen.Tab.Guests, book.CurrentTab);
            Assert.AreEqual(1, book.Pages.Count);
            Assert.AreEqual(string.Empty, book.TitleText, "Beatriz's page is blank");

            yield return Tap(_gamepad.rightShoulder);
            yield return Tap(_gamepad.rightShoulder);
            Assert.AreEqual(GuestBookScreen.Tab.Plan, book.CurrentTab);
            Assert.AreEqual(1, book.VisibleRoomCount);

            yield return Tap(_gamepad.buttonEast);
            Assert.IsFalse(book.IsVisible);
            Assert.AreEqual(GameState.Playing, _gameState.CurrentState);
        }

        [UnityTest]
        public IEnumerator FindingANote_OpensTheBookOnIt()
        {
            var book = MakeBook();
            yield return null;
            _flags.SetFlag("sandbox.f2_03.nota", 1);
            book.OpenAt("teste_nota");
            yield return null;
            yield return null;
            Assert.IsTrue(book.IsVisible);
            Assert.AreEqual(GuestBookScreen.Tab.Notes, book.CurrentTab);
            Assert.AreEqual(UiText.Get("livro.teste_nota.titulo"), book.TitleText);
        }
    }
}

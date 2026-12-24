#nullable enable

using System.Collections;
using Aurora.Core;
using Aurora.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Aurora.Tests.PlayMode
{
    // F4-06 "Testes": Back closes the credits and gives the focus back to the main menu.
    public class CreditsPlayModeTests : InputTestFixture
    {
        private const int CreditsItem = 4;

        private TestInputScope? _inputScope;
        private Gamepad _gamepad = null!;
        private GameObject _menus = null!;
        private GameObject _mainMenu = null!;
        private CreditsScreen _credits = null!;
        private IGameStateService _state = null!;

        public override void Setup()
        {
            base.Setup();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            _inputScope = TestInputScope.Push();
            if (!Services.TryGet(out _state))
            {
                _state = new GameStateService();
                Services.Register(_state);
            }

            if (_state.CurrentState != GameState.MainMenu)
                _state.SetState(GameState.MainMenu);
            Services.Get<IInputService>().SetContext(InputContext.UI);

            _menus = Document("TestMenus", "SO_OverlayPanelSettings", "UXML_Menus");
            _credits = _menus.AddComponent<CreditsScreen>();
            _credits.Configure(AssetDatabase.LoadAssetAtPath<CreditsDefinition>("Assets/_Project/Data/SO_Credits.asset"));
            _menus.SetActive(true);
            _mainMenu = Document("TestMainMenu", "SO_MainMenuPanelSettings", "UXML_MainMenu");
        }

        private static GameObject Document(string name, string panel, string tree)
        {
            var gameObject = new GameObject(name);
            gameObject.SetActive(false);
            var document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>($"Assets/_Project/UI/{panel}.asset");
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>($"Assets/_Project/UI/Menu/{tree}.uxml");
            return gameObject;
        }

        public override void TearDown()
        {
            UIRouter.Current.CloseAll(resume: false);
            Object.DestroyImmediate(_menus);
            Object.DestroyImmediate(_mainMenu);
            if (_state.CurrentState != GameState.Playing)
                _state.SetState(GameState.Playing);
            Time.timeScale = 1f;
            _inputScope?.Dispose();
            base.TearDown();
        }

        private IEnumerator Tap(UnityEngine.InputSystem.Controls.ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Back_HalfWay_ClosesThem_AndTheMainMenuHasTheFocus()
        {
            var main = _mainMenu.AddComponent<MainMenuScreen>();
            _mainMenu.SetActive(true);
            main.DismissSplash();
            yield return null;
            yield return null;
            Assert.IsTrue(main.IsVisible);
            for (var i = 0; i < 6 && main.SelectedIndex != CreditsItem; i++)
                yield return Tap(_gamepad.dpad.down);
            Assert.AreEqual(CreditsItem, main.SelectedIndex);

            yield return Tap(_gamepad.buttonSouth);
            Assert.IsTrue(_credits.IsVisible);
            yield return new WaitForSecondsRealtime(2f);
            Assert.Greater(_credits.Offset, 0f, "they roll on their own");
            Assert.Less(_credits.Offset, _credits.End);

            yield return Tap(_gamepad.buttonEast);
            Assert.IsFalse(_credits.IsVisible);
            Assert.IsTrue(main.IsVisible);
            Assert.IsFalse(main.IsCovered);
            Assert.AreEqual(CreditsItem, main.SelectedIndex);
            Assert.AreSame(main, UIRouter.Current.Top);
        }

        [UnityTest]
        public IEnumerator HeldDown_TheyReachTheEnd_AndStayOpen_AndStartAgainNextTime()
        {
            _credits.Show();
            yield return null;
            yield return null;
            Press(_gamepad.dpad.down);
            for (var limit = Time.realtimeSinceStartup + 30f; _credits.Offset < _credits.End && Time.realtimeSinceStartup < limit;)
                yield return null;
            Release(_gamepad.dpad.down);
            yield return null;
            Assert.Greater(_credits.End, 100f);
            Assert.AreEqual(_credits.End, _credits.Offset, 0.5f);
            Assert.IsTrue(_credits.IsVisible);

            _credits.Hide();
            yield return null;
            _credits.Show();
            yield return null;
            yield return null;
            Assert.AreEqual(0f, _credits.Offset);
        }

        [UnityTest]
        public IEnumerator Licences_HaveTheirOwnButton_AndBackReturnsToTheCredits()
        {
            _credits.Show();
            yield return null;
            yield return null;
            var length = _credits.End;
            yield return Tap(_gamepad.dpad.right);
            Assert.AreEqual(1, _credits.SelectedIndex);
            yield return Tap(_gamepad.buttonSouth);
            yield return null;
            Assert.IsTrue(_credits.ShowsLicences);
            Assert.AreEqual(0, _credits.SelectedIndex);
            Assert.Greater(_credits.End, length * 2f, "the long text is here");

            yield return Tap(_gamepad.buttonEast);
            Assert.IsTrue(_credits.IsVisible);
            Assert.IsFalse(_credits.ShowsLicences);
            yield return Tap(_gamepad.buttonEast);
            Assert.IsFalse(_credits.IsVisible);
        }

        [UnityTest]
        public IEnumerator Transparent_HasNoBook_AndRisesFromBelow()
        {
            _credits.ShowTransparent();
            yield return null;
            yield return null;
            var container = _menus.GetComponent<UIDocument>().rootVisualElement.Q("credits");
            Assert.Less(_credits.Offset, 0f);
            Assert.AreEqual(0f, container.resolvedStyle.backgroundColor.a);
            Assert.IsNull(container.Q(className: "credits__book").resolvedStyle.backgroundImage.texture);

            _credits.Hide();
            yield return null;
            _credits.Show();
            yield return null;
            Assert.Greater(container.resolvedStyle.backgroundColor.a, 0f, "from the menu it is the book again");
        }
    }
}

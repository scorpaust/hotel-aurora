#nullable enable

using Aurora.Core;
using Aurora.Input;
using Aurora.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aurora.Tests.EditMode
{
    // F4-02 "Testes / EditMode: round-trip de overrides; resolução de ícone por dispositivo".
    public class InputBindingsTests
    {
        private InputService _service = null!;
        private IInputBindings Bindings => _service.Bindings;

        [SetUp]
        public void SetUp() => _service = new InputService();

        // Not Dispose(): the generated wrapper calls Destroy(), illegal in Edit Mode (see InputServiceContextTests).
        [TearDown]
        public void TearDown() => _service.SetContext(InputContext.Dialogue);

        private static bool Has(InputAction action, string path)
        {
            foreach (var binding in action.bindings)
            {
                if (!binding.isComposite && binding.effectivePath == path)
                    return true;
            }

            return false;
        }

        [Test]
        public void Overrides_SurviveARoundTrip_OnBothDevices()
        {
            Bindings.Assign(RebindControl.Interact, false, "<Keyboard>/g");
            Bindings.Assign(RebindControl.Interact, true, "<Gamepad>/buttonWest");
            var json = Bindings.Save();

            var next = new InputService();
            next.Bindings.Load(json);
            Assert.AreEqual("<Keyboard>/g", next.Bindings.PathOf(RebindControl.Interact, false));
            Assert.AreEqual("<Gamepad>/buttonWest", next.Bindings.PathOf(RebindControl.Interact, true));
            Assert.IsTrue(Has(next.Gameplay.InteractHold, "<Keyboard>/g"));
            Assert.IsTrue(Has(next.Dialogue.Advance, "<Keyboard>/g"), "it also advances a conversation");
            Assert.IsTrue(Has(next.Mechanism.Confirm, "<Keyboard>/g"));
            Assert.IsFalse(Has(next.Dialogue.Advance, "<Keyboard>/e"));
            Assert.IsTrue(Has(next.Dialogue.Advance, "<Keyboard>/enter"), "Enter keeps working");
            next.SetContext(InputContext.Dialogue);
        }

        [Test]
        public void TakingAKeyInUse_SwapsTheTwo()
        {
            Assert.AreEqual(BindingCheck.Taken, Bindings.Check(RebindControl.Interact, false, "<Keyboard>/r", out var owner));
            Assert.AreEqual(RebindControl.Beatriz, owner);
            Bindings.Assign(RebindControl.Interact, false, "<Keyboard>/r");
            Assert.AreEqual("<Keyboard>/r", Bindings.PathOf(RebindControl.Interact, false));
            Assert.AreEqual("<Keyboard>/e", Bindings.PathOf(RebindControl.Beatriz, false));

            Bindings.Reset(RebindControl.Interact, false);
            Assert.IsTrue(Bindings.IsDefault(RebindControl.Interact, false));
            Assert.IsTrue(Bindings.IsDefault(RebindControl.Beatriz, false), "resetting one gives the other its key back");
        }

        [Test]
        public void ASecondKey_StopsWhileAnotherControlUsesIt()
        {
            Assert.IsTrue(Has(_service.Gameplay.Crouch, "<Keyboard>/c"));
            Bindings.Assign(RebindControl.Run, false, "<Keyboard>/c");
            Assert.IsFalse(Has(_service.Gameplay.Crouch, "<Keyboard>/c"));
            Bindings.Reset(RebindControl.Run, false);
            Assert.IsTrue(Has(_service.Gameplay.Crouch, "<Keyboard>/c"));
        }

        [Test]
        public void InteractOnTheSkipButton_LeavesSkipOnTheOldOne()
        {
            Bindings.Assign(RebindControl.Interact, true, "<Gamepad>/buttonEast"); // crouch's, and skip/give up elsewhere
            Assert.IsTrue(Has(_service.Dialogue.Advance, "<Gamepad>/buttonEast"));
            Assert.IsTrue(Has(_service.Dialogue.Skip, "<Gamepad>/buttonSouth"));
            Assert.IsFalse(Has(_service.Dialogue.Skip, "<Gamepad>/buttonEast"));
            Assert.IsTrue(Has(_service.Mechanism.Cancel, "<Gamepad>/buttonSouth"));
            Bindings.ResetAll();
            Assert.IsTrue(Has(_service.Dialogue.Skip, "<Gamepad>/buttonEast"));
            Assert.IsTrue(Has(_service.Dialogue.Advance, "<Gamepad>/buttonSouth"));
        }

        [Test]
        public void FixedKeys_CannotBeTaken()
        {
            foreach (var path in new[] { "<Keyboard>/escape", "<Keyboard>/upArrow" })
            {
                Assert.AreEqual(BindingCheck.Reserved, Bindings.Check(RebindControl.Run, false, path, out _));
                Bindings.Assign(RebindControl.Run, false, path);
                Assert.IsTrue(Bindings.IsDefault(RebindControl.Run, false));
            }

            Assert.AreEqual(BindingCheck.Reserved, Bindings.Check(RebindControl.Run, true, "<Gamepad>/start", out _));
            Assert.IsFalse(Bindings.CanRebind(RebindControl.MoveLeft, true));
            Assert.IsFalse(Bindings.CanRebind(RebindControl.GuestBook, true));
        }

        [Test]
        public void AnUnusableFile_LeavesTheOriginalControls()
        {
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("InputBindings"));
            Bindings.Load("{ not json");
            Assert.AreEqual("<Keyboard>/e", Bindings.PathOf(RebindControl.Interact, false));

            Bindings.Assign(RebindControl.Run, false, "<Keyboard>/g");
            var twoOnOneKey = Bindings.Save().Replace("<Keyboard>/g", "<Keyboard>/e");
            Bindings.Load(twoOnOneKey);
            Assert.AreEqual("<Keyboard>/leftShift", Bindings.PathOf(RebindControl.Run, false));
            Assert.AreEqual("<Keyboard>/e", Bindings.PathOf(RebindControl.Interact, false));
        }

        [Test]
        public void TheSameButton_LooksDifferentOnEachDevice()
        {
            Assert.AreEqual("A", ControlGlyph.For("<Gamepad>/buttonSouth", InputDeviceKind.Xbox).Text);
            Assert.AreEqual("A", ControlGlyph.For("<Gamepad>/buttonSouth", InputDeviceKind.SteamDeck).Text);
            Assert.AreEqual(GlyphSymbol.Cross, ControlGlyph.For("<Gamepad>/buttonSouth", InputDeviceKind.PlayStation).Symbol);
            Assert.AreEqual("LB", ControlGlyph.For("<Gamepad>/leftShoulder", InputDeviceKind.Xbox).Text);
            Assert.AreEqual("L1", ControlGlyph.For("<Gamepad>/leftShoulder", InputDeviceKind.PlayStation).Text);
            Assert.AreEqual("L1", ControlGlyph.For("<Gamepad>/leftShoulder", InputDeviceKind.SteamDeck).Text);
            Assert.AreEqual("Shift", ControlGlyph.For("<Keyboard>/leftShift", InputDeviceKind.KeyboardMouse).Text);
            Assert.AreEqual(GlyphSymbol.MouseRight, ControlGlyph.For("<Mouse>/rightButton", InputDeviceKind.KeyboardMouse).Symbol);
            Assert.AreEqual(GlyphShape.None, ControlGlyph.For(string.Empty, InputDeviceKind.Xbox).Shape);
        }

        [Test]
        public void Toggle_SwitchesOncePerPress_AndHoldFollowsTheButton()
        {
            var control = new HoldOrToggle();
            Assert.IsTrue(control.Read(true, true, true, 1));
            Assert.IsTrue(control.Read(true, true, true, 1), "read twice in a frame");
            Assert.IsTrue(control.Read(true, false, false, 2), "still on after letting go");
            Assert.IsFalse(control.Read(true, true, true, 3));
            Assert.IsTrue(control.Read(false, true, true, 4));
            Assert.IsFalse(control.Read(false, false, false, 5));
        }

        [Test]
        public void Toggle_IgnoresAButtonStillDownFromSomethingElse()
        {
            var control = new HoldOrToggle();
            control.Read(true, true, true, 1);
            control.Read(true, false, false, 2);
            control.IgnoreUntilReleased(3);
            Assert.IsTrue(control.Read(true, false, false, 3), "same frame: the buttons have not been read again yet");
            Assert.IsTrue(control.Read(true, true, true, 4), "down since before");
            Assert.IsTrue(control.Read(true, true, false, 5));
            Assert.IsTrue(control.Read(true, false, false, 6));
            Assert.IsFalse(control.Read(true, true, true, 7), "a press of its own");
        }

        [Test]
        public void ButtonsOfOneMakeOnly_AreRefused() =>
            Assert.AreEqual(BindingCheck.Reserved, Bindings.Check(RebindControl.Interact, true, "<DualSenseGamepadHID>/touchpadButton", out _));

        [Test]
        public void UiScale_GrowsOnlyWhileItFits()
        {
            var hud = new Vector2(1280f, 720f);
            var menus = new Vector2(1700f, 880f);
            Assert.AreEqual(1.5f, UiScaler.Fit(1.5f, new Vector2(1920f, 1080f), hud), 0.001f);
            Assert.AreEqual(1920f / 1700f, UiScaler.Fit(1.5f, new Vector2(1920f, 1080f), menus), 0.001f);
            Assert.AreEqual(0.8f, UiScaler.Fit(0.8f, new Vector2(1920f, 1080f), menus), 0.001f);
            Assert.GreaterOrEqual(UiScaler.Fit(1.5f, new Vector2(2560f, 1080f), menus), 1f);
        }
    }
}

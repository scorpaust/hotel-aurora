#nullable enable

using System.Collections;
using Aurora.Core;
using Aurora.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aurora.Tests.PlayMode
{
    public class LocalizationPlayModeTests
    {
        private sealed class FakeSettings : ISettingsService
        {
            public float TouchSize => 1f;
            public float TouchOpacity => 1f;
            public bool TouchMirrored => false;
            public bool TouchEffects => true;
            public string TouchPlacements => string.Empty;

            public void SetTouchSize(float value) { }
            public void SetTouchOpacity(float value) { }
            public void SetTouchMirrored(bool value) { }
            public void SetTouchEffects(bool value) { }
            public void SetTouchPlacements(string text) { }

            public Vector2Int ScreenSize => ScreenSizes.Automatic;

            public void SetScreenSize(Vector2Int value)
            {
            }

            public bool VSync => true;

            public void SetVSync(bool value)
            {
            }

            public int FrameLimit => 0;

            public void SetFrameLimit(int value)
            {
            }

            public float Brightness => 1f;

            public void SetBrightness(float value)
            {
            }

            public bool FilmGrain => false;

            public void SetFilmGrain(bool value)
            {
            }

            public event System.Action? Changed { add { } remove { } }
            public float MasterVolume => 1f;
            public void SetMasterVolume(float value) { }
            public float MusicVolume => 1f;
            public void SetMusicVolume(float value) { }
            public float SfxVolume => 1f;
            public void SetSfxVolume(float value) { }
            public float AmbienceVolume => 1f;
            public void SetAmbienceVolume(float value) { }
            public bool Fullscreen => true;
            public void SetFullscreen(bool value) { }
            public float LanternSensitivity => 1f;
            public void SetLanternSensitivity(float value) { }
            public void ResetToDefaults() { }
            public string LocaleCode { get; private set; } = string.Empty;
            public void SetLocaleCode(string code) => LocaleCode = code;
            public bool TolerantChase { get; private set; }
            public void SetTolerantChase(bool value) => TolerantChase = value;
            public bool ReduceFlashes { get; private set; }
            public void SetReduceFlashes(bool value) => ReduceFlashes = value;
            public bool ReduceCameraShake { get; private set; }
            public void SetReduceCameraShake(bool value) => ReduceCameraShake = value;
            public bool ToggleRun => false;
            public void SetToggleRun(bool value) { }
            public bool ToggleCrouch => false;
            public void SetToggleCrouch(bool value) { }
            public bool ToggleFocus => false;
            public void SetToggleFocus(bool value) { }
            public bool PlainTextBackground => false;
            public void SetPlainTextBackground(bool value) { }
            public bool BalloonNames => false;
            public void SetBalloonNames(bool value) { }
            public bool ThreatArrows => false;
            public void SetThreatArrows(bool value) { }
            public float Vibration => 1f;
            public void SetVibration(float value) { }
            public float UiScale => 1f;
            public void SetUiScale(float value) { }
            public int TextSize => 0;
            public void SetTextSize(int value) { }
            public string BindingOverrides => string.Empty;
            public void SetBindingOverrides(string json) { }
        }

        private ISettingsService? _realSettings;
        private FakeSettings _settings = null!;

        [SetUp]
        public void SetUp()
        {
            // The real one would write the test's language into this computer's settings file.
            _realSettings = Services.TryGet<ISettingsService>(out var real) ? real : null;
            _settings = new FakeSettings();
            Services.Register<ISettingsService>(_settings);
        }

        [TearDown]
        public void TearDown()
        {
            if (_realSettings != null)
                Services.Register(_realSettings);
        }

        private static IEnumerator SwitchTo(LocalizationService service, string code)
        {
            _ = service.SetLocaleAsync(code);
            while (!service.IsReady)
                yield return null;
        }

        [UnityTest]
        public IEnumerator Boot_RegistersTheService_AndItBecomesReady()
        {
            yield return null;
            Assert.IsTrue(Services.TryGet<ILocalizationService>(out var service));
            var deadline = Time.realtimeSinceStartup + 10f;
            while (!service.IsReady && Time.realtimeSinceStartup < deadline)
                yield return null;

            Assert.IsTrue(service.IsReady);
            CollectionAssert.AreEquivalent(new[] { "pt-PT", "en" }, service.AvailableLocales);
            Assert.AreNotEqual("ui.backpack.title", service.Get("ui.backpack.title"));
        }

        [UnityTest]
        public IEnumerator ChangingLanguage_ChangesTheTexts_TellsThePanels_AndIsRemembered()
        {
            var service = UiText.Service;
            yield return SwitchTo(service, "pt-PT");
            Assert.AreEqual("Mochila", service.Get("ui.backpack.title"));
            Assert.AreEqual("Na mão: Alicate", service.Format("ui.tool.in_hand", service.Get("item.pliers.name")));

            var changes = 0;
            void Count() => changes++;
            service.Changed += Count;
            yield return SwitchTo(service, "en");
            service.Changed -= Count;

            Assert.AreEqual(1, changes);
            Assert.AreEqual("en", _settings.LocaleCode);
            Assert.AreEqual("Backpack", service.Get("ui.backpack.title"));
            Assert.AreEqual("In hand: Pliers", service.Format("ui.tool.in_hand", service.Get("item.pliers.name")));
            Assert.AreEqual("no.such.key", service.Get("no.such.key"));
        }

        [UnityTest]
        public IEnumerator TwoQuickChanges_TheLastOneWins()
        {
            var service = UiText.Service;
            _ = service.SetLocaleAsync("en");
            yield return SwitchTo(service, "pt-PT");
            yield return null;
            yield return null;
            Assert.AreEqual("pt-PT", service.LocaleCode);
            Assert.AreEqual("Mochila", service.Get("ui.backpack.title"));
        }
    }
}

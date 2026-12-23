#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using Aurora.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>
    /// Options (F4-01, uispec.md §3.8): audio, video, controls and language. Everything applies and is
    /// saved as it changes. Only what really works is here: the music/effects volumes come with the
    /// mixer (F4-03), rebinding and accessibility with F4-02, the rest of video with F4-05.
    /// </summary>
    public sealed class OptionsScreen : MenuScreen
    {
        public enum Tab
        {
            Audio,
            Video,
            Controls,
            Language
        }

        private const string TabSelectedClass = "options__tab--selected";
        private const string PageHiddenClass = "options__page--hidden";
        private const string SwitchOnClass = "menu-switch--on";

        /// <summary>Controls whose own name is a phrase in English: said in the player's language. The rest ("E", "Shift", "LB") are what is printed on them.</summary>
        private static readonly Dictionary<string, string> NamedControls = new()
        {
            ["<Gamepad>/leftStick"] = "ui.key.left_stick",
            ["<Gamepad>/dpad/x"] = "ui.key.dpad",
            ["<Gamepad>/start"] = "ui.key.start",
            ["<Gamepad>/select"] = "ui.key.select",
            ["<Mouse>/leftButton"] = "ui.key.mouse_left",
            ["<Mouse>/rightButton"] = "ui.key.mouse_right",
            ["<Mouse>/scroll/y"] = "ui.key.mouse_wheel"
        };

        private static readonly Dictionary<string, string> PlayStationControls = new()
        {
            ["<Gamepad>/buttonSouth"] = "ui.key.ps_cross",
            ["<Gamepad>/buttonEast"] = "ui.key.ps_circle",
            ["<Gamepad>/buttonWest"] = "ui.key.ps_square",
            ["<Gamepad>/buttonNorth"] = "ui.key.ps_triangle"
        };

        private static readonly Tab[] Tabs = (Tab[])Enum.GetValues(typeof(Tab));

        private readonly List<VisualElement> _tabs = new();
        private readonly List<VisualElement> _pages = new();
        private readonly List<(Label label, Func<IGameplayActions, InputAction> action)> _bindings = new();
        private VisualElement _volumeFill = null!;
        private Label _volume = null!;
        private VisualElement _sensitivityFill = null!;
        private Label _sensitivity = null!;
        private VisualElement _fullscreen = null!;
        private Label _fullscreenText = null!;
        private Label _language = null!;
        private bool _drawnFullscreen;

        protected override string ContainerName => "options";
        public Tab CurrentTab { get; private set; }

        protected override void Build()
        {
            _tabs.Clear();
            _pages.Clear();
            foreach (var tab in Tabs)
            {
                var element = Container.Q<VisualElement>($"tab-{tab.ToString().ToLowerInvariant()}");
                element.RegisterCallback<ClickEvent>(_ =>
                {
                    if (ReadsInput)
                        OpenTab(tab, true);
                });
                _tabs.Add(element);
                _pages.Add(Container.Q<VisualElement>($"page-{tab.ToString().ToLowerInvariant()}"));
            }

            _volume = Container.Q<Label>("volume-value");
            _volumeFill = Container.Q<VisualElement>("volume-fill");
            _sensitivity = Container.Q<Label>("sensitivity-value");
            _sensitivityFill = Container.Q<VisualElement>("sensitivity-fill");
            _fullscreen = Container.Q<VisualElement>("fullscreen-switch");
            _fullscreenText = Container.Q<Label>("fullscreen-value");
            _language = Container.Q<Label>("language-value");
            foreach (var label in new[] { _volume, _sensitivity, _fullscreenText, _language })
                label.userData = string.Empty;

            Add(new MenuEntry(Container.Q<VisualElement>("row-volume"), adjust: ChangeVolume, available: () => CurrentTab == Tab.Audio));
            Add(new MenuEntry(Container.Q<VisualElement>("row-fullscreen"), adjust: _ => ToggleFullscreen(), available: () => CurrentTab == Tab.Video));
            Add(new MenuEntry(Container.Q<VisualElement>("row-sensitivity"), adjust: ChangeSensitivity, available: () => CurrentTab == Tab.Controls));
            Add(new MenuEntry(Container.Q<VisualElement>("row-language"), adjust: ChangeLanguage, available: () => CurrentTab == Tab.Language));
            Add(new MenuEntry(Container.Q<VisualElement>("options-reset"), AskReset));
            Add(new MenuEntry(Container.Q<VisualElement>("options-back"), Hide, isBack: true));
            BuildControlList();
        }

        protected override void OnDisable()
        {
            if (InputService != null)
                InputService.DeviceChanged -= OnDeviceChanged;
            base.OnDisable();
        }

        /// <summary>What each control does, only to read: changing them is F4-02.</summary>
        private void BuildControlList()
        {
            var list = Container.Q<VisualElement>("controls-list");
            list.Clear();
            _bindings.Clear();
            Binding("ui.controls.move", g => g.Move);
            Binding("ui.controls.run", g => g.Run);
            Binding("ui.controls.crouch", g => g.Crouch);
            Binding("ui.controls.interact", g => g.Interact);
            Binding("ui.controls.lantern", g => g.Lantern);
            Binding("ui.controls.focus", g => g.LanternFocus);
            Binding("ui.controls.tool", g => g.CycleTool);
            Binding("ui.controls.beatriz", g => g.CallBeatriz);
            Binding("ui.controls.backpack", g => g.Backpack);
            Binding("ui.controls.book", g => g.GuestBook);
            Binding("ui.controls.pause", g => g.Pause);

            void Binding(string key, Func<IGameplayActions, InputAction> action)
            {
                var row = new VisualElement { pickingMode = PickingMode.Ignore };
                row.AddToClassList("options__control");
                row.Add(KeyLabel(key, "options__control-name"));
                var value = ValueLabel("options__control-keys");
                row.Add(value);
                list.Add(row);
                _bindings.Add((value, action));
            }
        }

        public override void FocusFirst()
        {
            if (InputService != null)
            {
                InputService.DeviceChanged -= OnDeviceChanged;
                InputService.DeviceChanged += OnDeviceChanged;
            }

            OpenTab(Tab.Audio, false);
        }

        private void OnDeviceChanged(InputDeviceKind kind)
        {
            if (IsVisible)
                DrawBindings();
        }

        protected override void ReadExtraInput(IUiActions ui)
        {
            if (ui.TabRight.WasPressedThisFrame() && CurrentTab < Tabs[^1])
                OpenTab(CurrentTab + 1, true);
            else if (ui.TabLeft.WasPressedThisFrame() && CurrentTab > Tabs[0])
                OpenTab(CurrentTab - 1, true);
        }

        protected override void Update()
        {
            base.Update();
            // The browser (Esc) or Alt+Enter can change it behind our back.
            if (IsVisible && _drawnFullscreen != Screen.fullScreen)
                Refresh();
        }

        public void OpenTab(Tab tab, bool withSound)
        {
            CurrentTab = tab;
            for (var i = 0; i < _tabs.Count; i++)
            {
                _tabs[i].EnableInClassList(TabSelectedClass, i == (int)tab);
                _pages[i].EnableInClassList(PageHiddenClass, i != (int)tab);
            }

            if (withSound)
                MenuSounds.PlayTab();
            else
                WaitForNeutral();
            Select((int)tab);
        }

        protected override void Refresh()
        {
            if (Services.TryGet<ISettingsService>(out var settings))
            {
                var volume = Mathf.RoundToInt(settings.MasterVolume * 100f);
                _volume.text = UiText.Format("ui.options.percent", volume);
                _volumeFill.style.width = Length.Percent(volume);
                var sensitivity = Mathf.RoundToInt(settings.LanternSensitivity * 100f);
                _sensitivity.text = UiText.Format("ui.options.percent", sensitivity);
                _sensitivityFill.style.width = Length.Percent(Mathf.InverseLerp(
                    SettingsRange.MinSensitivity, SettingsRange.MaxSensitivity, settings.LanternSensitivity) * 100f);
            }

            _drawnFullscreen = Screen.fullScreen;
            _fullscreen.EnableInClassList(SwitchOnClass, _drawnFullscreen);
            _fullscreenText.text = UiText.Get(_drawnFullscreen ? "ui.options.on" : "ui.options.off");
            _language.text = UiText.Get($"language.{UiText.Service.LocaleCode}");
            DrawBindings();
        }

        private void DrawBindings()
        {
            if (InputService == null)
                return;
            var group = InputService.CurrentDevice == InputDeviceKind.KeyboardMouse ? "KeyboardMouse" : "Gamepad";
            foreach (var (label, action) in _bindings)
                label.text = DisplayOf(action(InputService.Gameplay), group, InputService.CurrentDevice);
        }

        /// <summary>The first way to do it on this device; the others would only make the list unreadable.</summary>
        private static string DisplayOf(InputAction action, string group, InputDeviceKind device)
        {
            for (var i = 0; i < action.bindings.Count; i++)
            {
                var binding = action.bindings[i];
                if (binding.isPartOfComposite)
                    continue;
                var inGroup = binding.isComposite
                    ? i + 1 < action.bindings.Count && (action.bindings[i + 1].groups ?? string.Empty).Contains(group)
                    : (binding.groups ?? string.Empty).Contains(group);
                if (!inGroup)
                    continue;
                var path = binding.effectivePath ?? string.Empty;
                if (NamedControls.TryGetValue(path, out var key) || (device == InputDeviceKind.PlayStation && PlayStationControls.TryGetValue(path, out key)))
                    return UiText.Get(key);
                return action.GetBindingDisplayString(i, InputBinding.DisplayStringOptions.DontIncludeInteractions);
            }

            return UiText.Get("ui.options.no_key");
        }

        private void ChangeVolume(int step)
        {
            if (!Services.TryGet<ISettingsService>(out var settings))
                return;
            settings.SetMasterVolume(settings.MasterVolume + step * 0.05f);
            Refresh();
        }

        private void ChangeSensitivity(int step)
        {
            if (!Services.TryGet<ISettingsService>(out var settings))
                return;
            settings.SetLanternSensitivity(settings.LanternSensitivity + step * 0.1f);
            Refresh();
        }

        private void ToggleFullscreen()
        {
            if (Services.TryGet<ISettingsService>(out var settings))
                SettingsApplier.SetFullscreen(settings, !Screen.fullScreen);
            Refresh();
        }

        private static void ChangeLanguage(int step)
        {
            if (!Services.TryGet<ILocalizationService>(out var texts) || !texts.IsReady)
                return;
            var locales = texts.AvailableLocales.ToList();
            var next = (locales.IndexOf(texts.LocaleCode) + step + locales.Count) % locales.Count;
            _ = texts.SetLocaleAsync(locales[next]);
        }

        private void AskReset() => Find<ConfirmScreen>()?.Ask("ui.confirm.reset", "ui.confirm.reset.yes", () =>
        {
            if (!Services.TryGet<ISettingsService>(out var settings))
                return;
            settings.ResetToDefaults();
            if (Application.platform != RuntimePlatform.WebGLPlayer)
                SettingsApplier.SetFullscreen(settings, true);
            Refresh();
        });
    }
}

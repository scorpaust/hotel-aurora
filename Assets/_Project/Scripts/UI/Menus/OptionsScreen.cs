#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using Aurora.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>
    /// Options (F4-01, F4-02, uispec.md §3.8): audio, video, controls, accessibility and language. Everything
    /// applies and is saved as it changes. Only what really works is here: the music/effects volumes
    /// come with the mixer (F4-03), the rest of video with F4-05.
    /// </summary>
    public sealed class OptionsScreen : MenuScreen
    {
        public enum Tab
        {
            Audio,
            Video,
            Controls,
            Access,
            Language
        }

        private const string TabSelectedClass = "options__tab--selected";
        private const string PageHiddenClass = "options__page--hidden";
        private const string SwitchOnClass = "menu-switch--on";

        private static readonly Tab[] Tabs = (Tab[])Enum.GetValues(typeof(Tab));
        private static readonly string[] TextSizeKeys = { "ui.options.text.normal", "ui.options.text.large", "ui.options.text.largest" };

        private readonly List<VisualElement> _tabs = new();
        private readonly List<VisualElement> _pages = new();
        private readonly List<Action> _drawRows = new();
        private bool _drawnFullscreen;

        protected override string ContainerName => "options";
        public Tab CurrentTab { get; private set; }

        private static ISettingsService? Settings => Services.TryGet<ISettingsService>(out var settings) ? settings : null;

        protected override void Build()
        {
            _tabs.Clear();
            _pages.Clear();
            _drawRows.Clear();
            foreach (var tab in Tabs)
            {
                var element = Container.Q<VisualElement>($"tab-{tab.ToString().ToLowerInvariant()}");
                element.RegisterCallback<ClickEvent>(_ =>
                {
                    if (ReadsInput)
                        OpenTab(tab, true);
                });
                _tabs.Add(element);
                var page = Container.Q<VisualElement>($"page-{tab.ToString().ToLowerInvariant()}");
                page.Clear();
                _pages.Add(page);
            }

            Slider(Tab.Audio, "ui.options.volume", s => s.MasterVolume, (s, step) => s.SetMasterVolume(s.MasterVolume + step * 0.05f), 0f, 1f);
            Slider(Tab.Audio, "ui.options.volume_music", s => s.MusicVolume, (s, step) => s.SetMusicVolume(s.MusicVolume + step * 0.05f), 0f, 1f);
            Slider(Tab.Audio, "ui.options.volume_sfx", s => s.SfxVolume, (s, step) => s.SetSfxVolume(s.SfxVolume + step * 0.05f), 0f, 1f);
            Slider(Tab.Audio, "ui.options.volume_ambience", s => s.AmbienceVolume, (s, step) => s.SetAmbienceVolume(s.AmbienceVolume + step * 0.05f), 0f, 1f);

            Switch(Tab.Video, "ui.options.fullscreen", _ => Screen.fullScreen, (s, _) => SettingsApplier.SetFullscreen(s, !Screen.fullScreen));

            Button(Tab.Controls, "ui.options.change_keys", () => Find<ControlsScreen>()?.Show());
            Slider(Tab.Controls, "ui.options.sensitivity", s => s.LanternSensitivity, (s, step) => s.SetLanternSensitivity(s.LanternSensitivity + step * 0.1f),
                SettingsRange.MinSensitivity, SettingsRange.MaxSensitivity);
            Choice(Tab.Controls, "ui.controls.run", s => HoldKey(s.ToggleRun), (s, _) => s.SetToggleRun(!s.ToggleRun));
            Choice(Tab.Controls, "ui.controls.crouch", s => HoldKey(s.ToggleCrouch), (s, _) => s.SetToggleCrouch(!s.ToggleCrouch));
            Choice(Tab.Controls, "ui.controls.focus", s => HoldKey(s.ToggleFocus), (s, _) => s.SetToggleFocus(!s.ToggleFocus));
            Slider(Tab.Controls, "ui.options.vibration", s => s.Vibration, ChangeVibration, 0f, 1f);

            Slider(Tab.Access, "ui.options.ui_scale", s => s.UiScale, (s, step) => s.SetUiScale(s.UiScale + step * 0.1f),
                SettingsRange.MinUiScale, SettingsRange.MaxUiScale);
            Choice(Tab.Access, "ui.options.text_size", s => TextSizeKeys[s.TextSize],
                (s, step) => s.SetTextSize((s.TextSize + step + SettingsRange.TextSizes) % SettingsRange.TextSizes));
            Switch(Tab.Access, "ui.options.text_background", s => s.PlainTextBackground, (s, on) => s.SetPlainTextBackground(on));
            Switch(Tab.Access, "ui.options.balloon_names", s => s.BalloonNames, (s, on) => s.SetBalloonNames(on));
            Switch(Tab.Access, "ui.options.threat_arrows", s => s.ThreatArrows, (s, on) => s.SetThreatArrows(on));
            Switch(Tab.Access, "ui.options.tolerant_chase", s => s.TolerantChase, (s, on) => s.SetTolerantChase(on));
            Switch(Tab.Access, "ui.options.reduce_flashes", s => s.ReduceFlashes, (s, on) => s.SetReduceFlashes(on));
            Switch(Tab.Access, "ui.options.reduce_shake", s => s.ReduceCameraShake, (s, on) => s.SetReduceCameraShake(on));

            Choice(Tab.Language, "ui.options.language", _ => $"language.{UiText.Service.LocaleCode}", (_, step) => ChangeLanguage(step));

            Add(new MenuEntry(Container.Q<VisualElement>("options-reset"), AskReset));
            Add(new MenuEntry(Container.Q<VisualElement>("options-back"), Hide, isBack: true));
        }

        private static string HoldKey(bool toggles) => toggles ? "ui.options.toggle" : "ui.options.hold";

        private VisualElement Row(Tab tab, string nameKey)
        {
            var row = new VisualElement();
            row.AddToClassList("menu-row");
            row.Add(KeyLabel(nameKey, "menu-row__name"));
            _pages[(int)tab].Add(row);
            return row;
        }

        private static VisualElement Part(string className, VisualElement? parent = null)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.AddToClassList(className);
            parent?.Add(element);
            return element;
        }

        private void AddRow(Tab tab, VisualElement row, Action<ISettingsService, int> change) =>
            Add(new MenuEntry(row, adjust: step =>
            {
                if (Settings is not { } settings)
                    return;
                change(settings, step);
                Refresh();
            }, available: () => CurrentTab == tab));

        private void Slider(Tab tab, string nameKey, Func<ISettingsService, float> read, Action<ISettingsService, int> change, float min, float max)
        {
            var row = Row(tab, nameKey);
            var value = Part("menu-value", row);
            Part("menu-arrow", value).AddToClassList("menu-arrow--left");
            var fill = Part("menu-slider__fill", Part("menu-slider", value));
            Part("menu-slider__knob", fill);
            Part("menu-arrow", value);
            var number = ValueLabel("menu-row__number");
            row.Add(number);
            _drawRows.Add(() =>
            {
                if (Settings is not { } settings)
                    return;
                var now = read(settings);
                number.text = now <= 0f ? UiText.Get("ui.options.off") : UiText.Format("ui.options.percent", Mathf.RoundToInt(now * 100f));
                fill.style.width = Length.Percent(Mathf.InverseLerp(min, max, now) * 100f);
            });
            AddRow(tab, row, change);
        }

        private void Switch(Tab tab, string nameKey, Func<ISettingsService, bool> read, Action<ISettingsService, bool> set)
        {
            var row = Row(tab, nameKey);
            var value = Part("menu-value", row);
            value.AddToClassList("menu-value--switch");
            var lever = Part("menu-switch", value);
            var text = ValueLabel("menu-row__number");
            row.Add(text);
            _drawRows.Add(() =>
            {
                var on = Settings is { } settings && read(settings);
                lever.EnableInClassList(SwitchOnClass, on);
                text.text = UiText.Get(on ? "ui.options.on" : "ui.options.off");
            });
            AddRow(tab, row, (settings, _) => set(settings, !read(settings)));
        }

        private void Choice(Tab tab, string nameKey, Func<ISettingsService, string> readKey, Action<ISettingsService, int> change)
        {
            var row = Row(tab, nameKey);
            var value = Part("menu-value", row);
            value.AddToClassList("menu-value--wide");
            Part("menu-arrow", value).AddToClassList("menu-arrow--left");
            var text = ValueLabel("menu-value__text");
            value.Add(text);
            Part("menu-arrow", value);
            _drawRows.Add(() =>
            {
                if (Settings is { } settings)
                    text.text = UiText.Get(readKey(settings));
            });
            AddRow(tab, row, change);
        }

        private void Button(Tab tab, string nameKey, Action open)
        {
            var row = Row(tab, nameKey);
            row.AddToClassList("menu-row--button");
            Part("menu-arrow", row);
            Add(new MenuEntry(row, open, available: () => CurrentTab == tab));
        }

        public override void FocusFirst() => OpenTab(Tab.Audio, false);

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
            Select(MenuNavigator.First(Items.Count, i => Items[i].IsAvailable));
        }

        protected override void Refresh()
        {
            _drawnFullscreen = Screen.fullScreen;
            foreach (var draw in _drawRows)
                draw();
        }

        /// <summary>Felt as it changes, or the number means nothing.</summary>
        private static void ChangeVibration(ISettingsService settings, int step)
        {
            settings.SetVibration(settings.Vibration + step * 0.1f);
            if (Services.TryGet<IVibrationService>(out var vibration))
                vibration.Play(VibrationKind.Sample);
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
            if (Settings is not { } settings)
                return;
            // The keys first: the settings then keep them empty, instead of being told again.
            if (Services.TryGet<IInputService>(out var input))
                input.Bindings.ResetAll();
            settings.ResetToDefaults();
            if (Application.platform != RuntimePlatform.WebGLPlayer)
                SettingsApplier.SetFullscreen(settings, true);
            Refresh();
        });
    }
}

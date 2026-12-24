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
    /// applies and is saved as it changes. Only what works on this platform is here.
    /// </summary>
    public sealed class OptionsScreen : SettingsMenuScreen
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

        private static readonly Tab[] Tabs = (Tab[])Enum.GetValues(typeof(Tab));
        private static readonly string[] TextSizeKeys = { "ui.options.text.normal", "ui.options.text.large", "ui.options.text.largest" };

        private readonly List<VisualElement> _tabs = new();
        private readonly List<VisualElement> _pages = new();
        private bool _drawnFullscreen;

        protected override string ContainerName => "options";
        public Tab CurrentTab { get; private set; }

        protected override bool OnPage(VisualElement page) => _pages[(int)CurrentTab] == page;

        protected override void Build()
        {
            base.Build();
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
                var page = Container.Q<VisualElement>($"page-{tab.ToString().ToLowerInvariant()}");
                page.Clear();
                _pages.Add(page);
            }

            var audio = _pages[(int)Tab.Audio];
            var video = _pages[(int)Tab.Video];
            var controls = _pages[(int)Tab.Controls];
            var access = _pages[(int)Tab.Access];
            var language = _pages[(int)Tab.Language];
            Slider(audio, "ui.options.volume", s => s.MasterVolume, (s, step) => s.SetMasterVolume(s.MasterVolume + step * 0.05f), 0f, 1f);
            Slider(audio, "ui.options.volume_music", s => s.MusicVolume, (s, step) => s.SetMusicVolume(s.MusicVolume + step * 0.05f), 0f, 1f);
            Slider(audio, "ui.options.volume_sfx", s => s.SfxVolume, (s, step) => s.SetSfxVolume(s.SfxVolume + step * 0.05f), 0f, 1f);
            Slider(audio, "ui.options.volume_ambience", s => s.AmbienceVolume, (s, step) => s.SetAmbienceVolume(s.AmbienceVolume + step * 0.05f), 0f, 1f);

            if (SettingsApplier.IsDesktop || SettingsApplier.IsWeb)
                Switch(video, "ui.options.fullscreen", _ => Screen.fullScreen, (s, _) => SettingsApplier.SetFullscreen(s, !Screen.fullScreen));
            if (SettingsApplier.IsDesktop)
            {
                Choice(video, "ui.options.resolution", SizeText, SettingsApplier.StepSize);
                Switch(video, "ui.options.vsync", s => s.VSync, (s, on) => s.SetVSync(on));
            }

            if (SettingsApplier.IsDesktop || SettingsApplier.IsWeb)
                Choice(video, "ui.options.frame_limit", s => FrameLimitText(s.FrameLimit),
                    (s, step) => s.SetFrameLimit(FramePacing.NextLimit(s.FrameLimit, step, SettingsApplier.IsWeb)),
                    s => SettingsApplier.IsWeb || !s.VSync);
            Button(video, "ui.options.brightness", () => Find<BrightnessScreen>()?.Show());
            // It moves on every frame, so whoever asks for fewer flashes does not get it (VideoEffects).
            Switch(video, "ui.options.film_grain", VideoEffects.ShowsGrain, (s, on) => s.SetFilmGrain(on), s => !s.ReduceFlashes);

            if (TouchControls.IsSupported)
                Button(controls, "ui.touch.title", () => Find<TouchOptionsScreen>()?.Show());
            Button(controls, "ui.options.change_keys", () => Find<ControlsScreen>()?.Show());
            Slider(controls, "ui.options.sensitivity", s => s.LanternSensitivity, (s, step) => s.SetLanternSensitivity(s.LanternSensitivity + step * 0.1f),
                SettingsRange.MinSensitivity, SettingsRange.MaxSensitivity);
            Choice(controls, "ui.controls.run", s => HoldText(s.ToggleRun), (s, _) => s.SetToggleRun(!s.ToggleRun));
            Choice(controls, "ui.controls.crouch", s => HoldText(s.ToggleCrouch), (s, _) => s.SetToggleCrouch(!s.ToggleCrouch));
            Choice(controls, "ui.controls.focus", s => HoldText(s.ToggleFocus), (s, _) => s.SetToggleFocus(!s.ToggleFocus));
            Slider(controls, "ui.options.vibration", s => s.Vibration, ChangeVibration, 0f, 1f);

            Slider(access, "ui.options.ui_scale", s => s.UiScale, (s, step) => s.SetUiScale(s.UiScale + step * 0.1f),
                SettingsRange.MinUiScale, SettingsRange.MaxUiScale);
            Choice(access, "ui.options.text_size", s => UiText.Get(TextSizeKeys[s.TextSize]),
                (s, step) => s.SetTextSize((s.TextSize + step + SettingsRange.TextSizes) % SettingsRange.TextSizes));
            Switch(access, "ui.options.text_background", s => s.PlainTextBackground, (s, on) => s.SetPlainTextBackground(on));
            Switch(access, "ui.options.balloon_names", s => s.BalloonNames, (s, on) => s.SetBalloonNames(on));
            Switch(access, "ui.options.threat_arrows", s => s.ThreatArrows, (s, on) => s.SetThreatArrows(on));
            Switch(access, "ui.options.tolerant_chase", s => s.TolerantChase, (s, on) => s.SetTolerantChase(on));
            Switch(access, "ui.options.reduce_flashes", s => s.ReduceFlashes, (s, on) => s.SetReduceFlashes(on));
            Switch(access, "ui.options.reduce_shake", s => s.ReduceCameraShake, (s, on) => s.SetReduceCameraShake(on));

            Choice(language, "ui.options.language", _ => UiText.Get($"language.{UiText.Service.LocaleCode}"), (_, step) => ChangeLanguage(step));

            Add(new MenuEntry(Container.Q<VisualElement>("options-reset"), AskReset));
            Add(new MenuEntry(Container.Q<VisualElement>("options-back"), Hide, isBack: true));
        }

        private static string HoldText(bool toggles) => UiText.Get(toggles ? "ui.options.toggle" : "ui.options.hold");

        private static string SizeText(ISettingsService settings)
        {
            var size = ScreenSizes.Usable(settings.ScreenSize, SettingsApplier.SizeChoices());
            return size == ScreenSizes.Automatic ? UiText.Get("ui.options.automatic") : UiText.Format("ui.options.size", size.x, size.y);
        }

        private static string FrameLimitText(int limit) => limit > 0
            ? UiText.Format("ui.options.fps", limit)
            : UiText.Get(SettingsApplier.IsWeb ? "ui.options.automatic_limit" : "ui.options.no_limit");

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
            base.Refresh();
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
            Select(SelectedIndex);
        });
    }
}

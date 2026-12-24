#nullable enable

using Aurora.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>
    /// Setting the brightness (F4-05): three keys on black, the left one meant to be barely there. The keys are
    /// UI, which the game's exposure does not touch, so they do the same sum themselves (Brightness.Grey).
    /// </summary>
    public sealed class BrightnessScreen : MenuScreen
    {
        private const float Step = 0.05f;

        /// <summary>Almost black, dim (the darkest things that matter in a room) and clear.</summary>
        private static readonly float[] Greys = { 0.07f, 0.18f, 0.5f };

        private readonly CalibrationKey[] _keys = new CalibrationKey[Greys.Length];
        private VisualElement _fill = null!;
        private Label _number = null!;

        protected override string ContainerName => "brightness";

        private static ISettingsService? Settings => Services.TryGet<ISettingsService>(out var settings) ? settings : null;

        protected override void Build()
        {
            var picture = Container.Q<VisualElement>("brightness-picture");
            picture.Clear();
            for (var i = 0; i < _keys.Length; i++)
                picture.Add(_keys[i] = new CalibrationKey());
            _fill = Container.Q<VisualElement>("brightness-fill");
            _number = Container.Q<Label>("brightness-number");
            _number.userData = string.Empty;

            Add(new MenuEntry(Container.Q<VisualElement>("brightness-row"), adjust: step => Change(now => now + step * Step)));
            Add(new MenuEntry(Container.Q<VisualElement>("brightness-reset"), () => Change(_ => SettingsRange.DefaultBrightness)));
            Add(new MenuEntry(Container.Q<VisualElement>("brightness-back"), Hide, isBack: true));
        }

        private void Change(System.Func<float, float> next)
        {
            if (Settings is not { } settings)
                return;
            settings.SetBrightness(next(settings.Brightness));
            Refresh();
        }

        protected override void Refresh()
        {
            if (Settings is not { } settings)
                return;
            var brightness = settings.Brightness;
            for (var i = 0; i < _keys.Length; i++)
                _keys[i].Color = Brightness.Grey(Greys[i], brightness);
            _number.text = UiText.Format("ui.options.percent", Mathf.RoundToInt(brightness * 100f));
            _fill.style.width = Length.Percent(Mathf.InverseLerp(SettingsRange.MinBrightness, SettingsRange.MaxBrightness, brightness) * 100f);
        }
    }
}

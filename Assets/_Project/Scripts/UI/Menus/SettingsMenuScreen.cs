#nullable enable

using System;
using System.Collections.Generic;
using Aurora.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>
    /// A menu made of rows that change a setting: sliders, switches, choices (F4-01), and buttons that open
    /// another screen. Every change applies at once and redraws all the rows.
    /// </summary>
    public abstract class SettingsMenuScreen : MenuScreen
    {
        private const string SwitchOnClass = "menu-switch--on";

        private readonly List<Action> _drawRows = new();

        protected static ISettingsService? Settings => Services.TryGet<ISettingsService>(out var settings) ? settings : null;

        /// <summary>False while the page these rows are on is not the one showing.</summary>
        protected virtual bool OnPage(VisualElement page) => true;

        protected override void Build() => _drawRows.Clear();

        protected override void Refresh()
        {
            foreach (var draw in _drawRows)
                draw();
        }

        private static VisualElement Row(VisualElement page, string nameKey)
        {
            var row = new VisualElement();
            row.AddToClassList("menu-row");
            row.Add(KeyLabel(nameKey, "menu-row__name"));
            page.Add(row);
            return row;
        }

        private static VisualElement Part(string className, VisualElement? parent = null)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.AddToClassList(className);
            parent?.Add(element);
            return element;
        }

        private void AddRow(VisualElement page, VisualElement row, Action<ISettingsService, int> change, Func<ISettingsService, bool>? applies = null) =>
            Add(new MenuEntry(row, adjust: step =>
            {
                if (Settings is not { } settings)
                    return;
                change(settings, step);
                Refresh();
                Select(SelectedIndex); // one setting can make another one count or not
            }, available: () => OnPage(page) && (applies == null || (Settings is { } settings && applies(settings)))));

        protected void Slider(VisualElement page, string nameKey, Func<ISettingsService, float> read, Action<ISettingsService, int> change, float min, float max)
        {
            var row = Row(page, nameKey);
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
            AddRow(page, row, change);
        }

        protected void Switch(VisualElement page, string nameKey, Func<ISettingsService, bool> read, Action<ISettingsService, bool> set, Func<ISettingsService, bool>? applies = null)
        {
            var row = Row(page, nameKey);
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
            AddRow(page, row, (settings, _) => set(settings, !read(settings)), applies);
        }

        protected void Choice(VisualElement page, string nameKey, Func<ISettingsService, string> read, Action<ISettingsService, int> change, Func<ISettingsService, bool>? applies = null)
        {
            var row = Row(page, nameKey);
            var value = Part("menu-value", row);
            value.AddToClassList("menu-value--wide");
            Part("menu-arrow", value).AddToClassList("menu-arrow--left");
            var text = ValueLabel("menu-value__text");
            value.Add(text);
            Part("menu-arrow", value);
            _drawRows.Add(() =>
            {
                if (Settings is { } settings)
                    text.text = read(settings);
            });
            AddRow(page, row, change, applies);
        }

        protected void Button(VisualElement page, string nameKey, Action open)
        {
            var row = Row(page, nameKey);
            row.AddToClassList("menu-row--button");
            Part("menu-arrow", row);
            Add(new MenuEntry(row, open, available: () => OnPage(page)));
        }
    }
}

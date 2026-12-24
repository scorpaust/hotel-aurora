#nullable enable

using System;
using System.Collections.Generic;
using Aurora.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>
    /// Base of the system menus (F4-01): a set of items moved through with the UI action map (keyboard
    /// and gamepad alike), with the mouse as an extra. Like the backpack, it does not use UI
    /// Toolkit's focus. A screen is one named container of the document; labels carry their text key.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public abstract class MenuScreen : UIScreen
    {
        private const string HiddenClass = "menu-screen--hidden";
        private const string SelectedClass = "menu-item--selected";
        private const string UnavailableClass = "menu-item--unavailable";
        private const float RepeatDelay = 0.4f;
        private const float RepeatInterval = 0.12f;

        private static readonly Dictionary<Type, MenuScreen> Open = new();

        private readonly DirectionEdgeDetector _edge = new();
        private readonly List<MenuEntry> _items = new();
        private CardinalDirection _held;
        private bool _waitForNeutral;
        private float _repeatAt;
        private bool _waitForRelease;
        private int _releasedFrame = -1;
        private IInputService? _input;

        protected abstract string ContainerName { get; }

        /// <summary>Columns of the item grid; 1 is a plain list, where left/right adjust.</summary>
        protected virtual int Columns => 1;

        /// <summary>False while something else has the player's keys (waiting for a new one, F4-02).</summary>
        protected virtual bool ReadsNavigation => true;

        protected VisualElement Container { get; private set; } = null!;
        protected IInputService? InputService => _input;

        public IReadOnlyList<MenuEntry> Items => _items;
        public int SelectedIndex { get; private set; } = -1;

        /// <summary>The one screen of this kind, wherever it lives.</summary>
        public static T? Find<T>() where T : MenuScreen => Open.TryGetValue(typeof(T), out var screen) ? (T)screen : null;

        protected virtual void OnEnable()
        {
            Open[GetType()] = this;
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            root.style.flexGrow = 1;
            Container = root.Q<VisualElement>(ContainerName);
            Container.Query<Label>().ForEach(label => label.userData ??= label.text);

            _items.Clear();
            Build();
            foreach (var item in _items)
                Listen(item);
            UiText.Loaded += OnTextsChanged;
            UiText.Preload();
            Translate();
            ApplyVisibility();
        }

        protected virtual void OnDisable()
        {
            UiText.Loaded -= OnTextsChanged;
            Hide();
            if (Open.TryGetValue(GetType(), out var screen) && screen == this)
                Open.Remove(GetType());
        }

        /// <summary>Finds the elements and adds the items, once per enabling.</summary>
        protected abstract void Build();

        /// <summary>Puts the current values on screen: on opening, on coming back and on a language change.</summary>
        protected virtual void Refresh()
        {
        }

        /// <summary>Extra input of this screen (tabs), after navigation.</summary>
        protected virtual void ReadExtraInput(IUiActions ui)
        {
        }

        protected virtual void GoBack()
        {
            MenuSounds.PlayBack();
            Hide();
        }

        protected void Add(MenuEntry item)
        {
            item.Element.AddToClassList("menu-item");
            _items.Add(item);
        }

        protected virtual void Update()
        {
            if (_input == null)
            {
                if (!Services.TryGet<IInputService>(out var input))
                    return;
                _input = input;
            }

            if (!ReadsInput || !ReadsNavigation)
            {
                _held = CardinalDirection.None;
                return;
            }

            var ui = _input.UI;
            if (_waitForRelease)
            {
                if (ui.Submit.IsPressed() || ui.Back.IsPressed() || ui.Cancel.IsPressed() || ui.Click.IsPressed())
                    return;
                _waitForRelease = false;
                _releasedFrame = Time.frameCount;
            }

            if (ui.Back.WasPressedThisFrame() || ui.Cancel.WasPressedThisFrame())
            {
                GoBack();
                return;
            }

            if (ui.Submit.WasPressedThisFrame())
            {
                Activate(SelectedIndex);
                return;
            }

            var direction = ReadDirection(ui.Navigate.ReadValue<Vector2>());
            if (direction != CardinalDirection.None)
                Navigate(direction);
            ReadExtraInput(ui);
        }

        /// <summary>One step per press, then repeating while held (a slider from end to end).</summary>
        private CardinalDirection ReadDirection(Vector2 value)
        {
            // A stick still pushed from the screen before must not move the selection of this one.
            if (_waitForNeutral)
            {
                if (CardinalDirections.FromVector(value, CardinalDirections.DefaultThreshold) != CardinalDirection.None)
                    return CardinalDirection.None;
                _waitForNeutral = false;
            }

            var now = Time.unscaledTime;
            var fired = _edge.Update(value);
            var current = CardinalDirections.FromVector(value, CardinalDirections.DefaultThreshold);
            if (fired != CardinalDirection.None)
            {
                _held = fired;
                _repeatAt = now + RepeatDelay;
                return fired;
            }

            if (current == CardinalDirection.None || current != _held || now < _repeatAt)
                return CardinalDirection.None;
            _repeatAt = now + RepeatInterval;
            return current;
        }

        private void Navigate(CardinalDirection direction)
        {
            if (Columns == 1 && direction is CardinalDirection.Left or CardinalDirection.Right)
            {
                if (SelectedIndex >= 0 && _items[SelectedIndex].Adjust is { } adjust)
                {
                    adjust(direction == CardinalDirection.Right ? 1 : -1);
                    MenuSounds.PlayMove();
                }

                return;
            }

            Select(MenuNavigator.Move(SelectedIndex, direction, Columns, _items.Count, i => _items[i].IsAvailable), true);
        }

        protected void Select(int index, bool withSound = false)
        {
            if (withSound && index != SelectedIndex)
                MenuSounds.PlayMove();
            SelectedIndex = index;
            for (var i = 0; i < _items.Count; i++)
            {
                _items[i].Element.EnableInClassList(SelectedClass, i == index);
                _items[i].Element.EnableInClassList(UnavailableClass, !_items[i].IsAvailable);
            }
        }

        private void Activate(int index)
        {
            if (index < 0 || index >= _items.Count || !_items[index].IsAvailable)
                return;

            var item = _items[index];
            if (item.Submit == null)
            {
                item.Adjust?.Invoke(1);
                MenuSounds.PlayMove();
                return;
            }

            if (item.IsBack)
                MenuSounds.PlayBack();
            else
                MenuSounds.PlayConfirm();
            item.Submit();
        }

        private void Listen(MenuEntry item)
        {
            var index = _items.IndexOf(item);
            item.Element.RegisterCallback<PointerEnterEvent>(_ =>
            {
                if (ReadsInput && ReadsNavigation && item.IsAvailable)
                    Select(index, true);
            });
            item.Element.RegisterCallback<ClickEvent>(e =>
            {
                if (!ReadsInput || !ReadsNavigation || _waitForRelease || Time.frameCount == _releasedFrame || !item.IsAvailable)
                    return;
                Select(index);
                // On a row that adjusts, the left half of its value goes down and the right half goes up.
                if (item.Submit == null && item.Adjust != null && item.Element.Q(className: "menu-value") is { } value)
                {
                    item.Adjust(e.position.x < value.worldBound.center.x ? -1 : 1);
                    MenuSounds.PlayMove();
                    return;
                }

                Activate(index);
            });
        }

        public override void FocusFirst()
        {
            WaitForNeutral();
            Select(MenuNavigator.First(_items.Count, i => _items[i].IsAvailable));
        }

        /// <summary>The button chosen for a control may be the one that answers here: only from its next press on (F4-02).</summary>
        protected void WaitForRelease() => _waitForRelease = true;

        protected void WaitForNeutral()
        {
            _edge.Reset();
            _held = CardinalDirection.None;
            _waitForNeutral = true;
        }

        protected override bool OnShowing() => Container != null;

        protected override void OnShown()
        {
            Refresh();
            ApplyVisibility();
        }

        protected override void OnHidden() => ApplyVisibility();

        protected override void OnCovered() => ApplyVisibility();

        protected override void OnUncovered()
        {
            Refresh();
            ApplyVisibility();
            // What was selected may be gone by now (a deleted save).
            if (SelectedIndex < 0 || SelectedIndex >= _items.Count || !_items[SelectedIndex].IsAvailable)
                FocusFirst();
            else
                Select(SelectedIndex);
        }

        /// <summary>Stays drawn under the screen on top of it (the main menu behind the options).</summary>
        protected virtual bool ShowsWhenCovered => false;

        private void ApplyVisibility()
        {
            if (Container == null)
                return;
            var visible = IsVisible && (!IsCovered || ShowsWhenCovered);
            Container.EnableInClassList(HiddenClass, !visible);
            Container.pickingMode = visible ? PickingMode.Position : PickingMode.Ignore;
        }

        private void OnTextsChanged()
        {
            Translate();
            if (IsVisible)
                Refresh();
        }

        private void Translate() => Container.Query<Label>().ForEach(label =>
        {
            if (label.userData is string key && !string.IsNullOrEmpty(key))
                label.text = UiText.Get(key);
        });

        /// <summary>A label whose text is a key: drawn now and again when the language changes.</summary>
        protected static Label KeyLabel(string key, params string[] classes)
        {
            var label = new Label(UiText.Get(key)) { userData = key, pickingMode = PickingMode.Ignore };
            foreach (var name in classes)
                label.AddToClassList(name);
            return label;
        }

        /// <summary>A label the screen fills in itself.</summary>
        protected static Label ValueLabel(params string[] classes)
        {
            var label = new Label { userData = string.Empty, pickingMode = PickingMode.Ignore };
            foreach (var name in classes)
                label.AddToClassList(name);
            return label;
        }
    }
}

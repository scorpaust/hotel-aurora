#nullable enable

using Aurora.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>
    /// The credits (F4-06, uispec.md §3.10): rolling up the right-hand page of the open guest book from the
    /// main menu, or over whatever is on screen (the closing book of the ending, F6-06). Up and down, or the
    /// wheel, hurry them or go back and stop them; Back leaves at any time.
    /// </summary>
    public sealed class CreditsScreen : MenuScreen
    {
        private const string TransparentClass = "credits--transparent";
        private const float HoldSeconds = 1.5f;
        private const float WheelStep = 40f;

        [SerializeField] private CreditsDefinition? _definition;

        private VisualElement _view = null!;
        private VisualElement _text = null!;
        private CreditsRoll? _roll;
        private bool _transparent;
        private bool _starts;
        private bool _waitsForNeutral;

        protected override string ContainerName => "credits";

        /// <summary>How far the text has risen, and where it stops.</summary>
        public float Offset => _roll?.Offset ?? 0f;
        public float End => _text.layout.height - _view.layout.height;

        /// <summary>Without the book, over what is already there.</summary>
        public void ShowTransparent()
        {
            _transparent = true;
            Show();
            _transparent = false;
        }

        protected override void Build()
        {
            _view = Container.Q<VisualElement>("credits-view");
            _text = Container.Q<VisualElement>("credits-text");
            _text.Clear();
            if (_definition != null)
            {
                _roll = new CreditsRoll(_definition.Speed);
                foreach (var section in _definition.Sections)
                    _text.Add(SectionOf(section));
            }

            Container.UnregisterCallback<WheelEvent>(OnWheel);
            Container.RegisterCallback<WheelEvent>(OnWheel);
            Add(new MenuEntry(Container.Q<VisualElement>("credits-back"), Hide, isBack: true));
        }

        private static VisualElement SectionOf(CreditsDefinition.Section section)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.AddToClassList("credits__section");
            element.Add(KeyLabel(section.TitleKey, "credits__title"));
            foreach (var name in section.Names)
                element.Add(Written(name, "credits__name"));
            foreach (var key in section.NoteKeys)
                element.Add(KeyLabel(key, "credits__note"));
            if (!string.IsNullOrEmpty(section.Legal))
                element.Add(Written(section.Legal, "credits__legal"));
            return element;
        }

        private static Label Written(string text, string style)
        {
            var label = ValueLabel(style);
            label.text = text;
            return label;
        }

        protected override void OnShown()
        {
            Container.EnableInClassList(TransparentClass, _transparent);
            _starts = true;
            _waitsForNeutral = true; // the stick that chose this item must not hurry them
            _text.style.visibility = Visibility.Hidden; // until its size is known
            base.OnShown();
        }

        protected override void Update()
        {
            base.Update();
            if (!IsVisible || _roll == null || !(_view.layout.height > 0f) || !(_text.layout.height > 0f))
                return;

            if (_starts)
            {
                _starts = false;
                var overlay = Container.ClassListContains(TransparentClass);
                _roll.Restart(overlay ? -_view.layout.height : 0f, overlay ? 0f : HoldSeconds);
                _text.style.visibility = StyleKeyword.Null;
            }

            var held = ReadsInput && InputService != null
                ? CardinalDirections.FromVector(InputService.UI.Navigate.ReadValue<Vector2>(), CardinalDirections.DefaultThreshold)
                : CardinalDirection.None;
            if (held == CardinalDirection.None)
                _waitsForNeutral = false;
            else if (_waitsForNeutral)
                held = CardinalDirection.None;
            _roll.Tick(Time.unscaledDeltaTime, held == CardinalDirection.Down ? 1 : held == CardinalDirection.Up ? -1 : 0, End);
            Place();
        }

        private void OnWheel(WheelEvent e)
        {
            if (!ReadsInput || _roll == null || _starts)
                return;
            _roll.Move(e.delta.y * WheelStep, End);
            Place();
        }

        private void Place() => _text.style.translate = new Translate(0f, -Offset);

        /// <summary>Editor tooling only.</summary>
        public void Configure(CreditsDefinition definition) => _definition = definition;
    }
}

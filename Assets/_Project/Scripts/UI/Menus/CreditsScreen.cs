#nullable enable

using Aurora.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>
    /// The credits (F4-06, uispec.md §3.10): rolling up the right-hand page of the open guest book from the
    /// main menu, or over whatever is on screen (the closing book of the ending, F6-06). Up and down, or the
    /// wheel, hurry them or go back and stop them; Back leaves at any time. The licences of what the game
    /// is made with roll on the same page, behind their own button; Back returns from them to the credits.
    /// </summary>
    public sealed class CreditsScreen : MenuScreen
    {
        private const string TransparentClass = "credits--transparent";
        private const float HoldSeconds = 1.5f;
        private const float WheelStep = 40f;

        [SerializeField] private CreditsDefinition? _definition;

        private VisualElement _view = null!;
        private VisualElement _text = null!;
        private VisualElement _credits = null!;
        private VisualElement _licences = null!;
        private VisualElement _licencesButton = null!;
        private CreditsRoll? _roll;
        private bool _transparent;
        private bool _starts;
        private bool _waitsForNeutral;

        protected override string ContainerName => "credits";
        protected override int Columns => 2;

        public bool ShowsLicences { get; private set; }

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
            _text.Add(_credits = new VisualElement { pickingMode = PickingMode.Ignore });
            _text.Add(_licences = new VisualElement { pickingMode = PickingMode.Ignore });
            if (_definition != null)
            {
                _roll = new CreditsRoll(_definition.Speed);
                foreach (var section in _definition.Sections)
                    _credits.Add(SectionOf(section));
                foreach (var section in _definition.Licences)
                    _licences.Add(SectionOf(section));
            }

            Container.UnregisterCallback<WheelEvent>(OnWheel);
            Container.RegisterCallback<WheelEvent>(OnWheel);
            _licencesButton = Container.Q<VisualElement>("credits-licences");
            Add(new MenuEntry(Container.Q<VisualElement>("credits-back"), Leave, isBack: true));
            Add(new MenuEntry(_licencesButton, () => Open(licences: true), available: () => !ShowsLicences && !IsTransparent));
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

        private bool IsTransparent => Container.ClassListContains(TransparentClass);

        protected override void GoBack()
        {
            MenuSounds.PlayBack();
            Leave();
        }

        private void Leave()
        {
            if (ShowsLicences)
                Open(licences: false);
            else
                Hide();
        }

        /// <summary>Puts one of the two texts on the page, from its beginning.</summary>
        private void Open(bool licences)
        {
            ShowsLicences = licences;
            _credits.style.display = licences ? DisplayStyle.None : DisplayStyle.Flex;
            _licences.style.display = licences ? DisplayStyle.Flex : DisplayStyle.None;
            _licencesButton.style.display = licences || IsTransparent ? DisplayStyle.None : DisplayStyle.Flex;
            _starts = true;
            _waitsForNeutral = true; // the stick that chose this item must not hurry them
            _text.style.visibility = Visibility.Hidden; // until its size is known
            Select(0);
        }

        protected override void OnShown()
        {
            Container.EnableInClassList(TransparentClass, _transparent);
            Open(licences: false);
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
                _roll.Restart(IsTransparent ? -_view.layout.height : 0f, IsTransparent ? 0f : HoldSeconds);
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

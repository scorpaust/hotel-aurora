#nullable enable

using System.Collections.Generic;
using Aurora.Core;
using Aurora.Narrative;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>
    /// The conversation box (F2-01, uispec.md §3.4), in Boot on its own Dialogue panel: portrait,
    /// name, typewritten line and up to 4 choices. Draws whatever the DialogueRunner is at and
    /// turns the Dialogue action map into Advance/Choose/Skip. Looks live in USS_Dialogue.uss.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class DialoguePanel : MonoBehaviour
    {
        private const int MaxChoices = 4; // uispec.md §3.4
        private const string VisibleClass = "dialogue--visible";
        private const string NoPortraitClass = "dialogue--no-portrait";
        private const string ChoicesVisibleClass = "dialogue__choices--visible";
        private const string SelectedClass = "dialogue__choice--selected";
        private const string MarkerVisibleClass = "dialogue__marker--visible";
        private const string MarkerPulseClass = "dialogue__marker--pulse";

        [SerializeField] private SpeakerCatalog? _speakers;

        [Tooltip("Typing speed; 0 = whole line at once (an option in F4-01).")]
        [SerializeField] private float _charactersPerSecond = 45f;
        [SerializeField] private float _markerHalfPeriod = 0.5f;

        private readonly TypewriterText _typewriter = new();
        private readonly List<Label> _choiceLabels = new();

        private VisualElement _dialogue = null!;
        private VisualElement _portrait = null!;
        private VisualElement _choices = null!;
        private VisualElement _marker = null!;
        private Label _name = null!;
        private Label _line = null!;

        private DialogueRunner? _runner;
        private IInputService? _input;
        private int _selected;
        private bool _choicesShown;
        private float _markerTimer;

        public bool IsVisible { get; private set; }
        public bool IsTyping => !_typewriter.IsComplete;
        public int SelectedChoice => _selected;
        public string LineText => _typewriter.Text;

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            root.style.flexGrow = 1;

            _dialogue = root.Q<VisualElement>("dialogue");
            _portrait = root.Q<VisualElement>("portrait");
            _choices = root.Q<VisualElement>("choices");
            _marker = root.Q<VisualElement>("marker");
            _name = root.Q<Label>("name");
            _line = root.Q<Label>("line");

            _choiceLabels.Clear();
            for (var i = 0; i < MaxChoices; i++)
            {
                var index = i;
                var label = root.Q<Label>($"choice-{i}");
                label.RegisterCallback<ClickEvent>(_ => ChooseByHand(index));
                _choiceLabels.Add(label);
            }

            // A tap on the card, or anywhere around it, goes on (F4-07).
            root.RegisterCallback<ClickEvent>(e =>
            {
                if (e.target is not Label label || !_choiceLabels.Contains(label))
                    AdvanceByHand();
            });

            UiText.Loaded += Redraw;
            UiText.Preload();
        }

        private void OnDisable()
        {
            UiText.Loaded -= Redraw;
            if (_runner != null)
            {
                _runner.LineChanged -= Draw;
                _runner.Ended -= Close;
            }

            _runner = null;
            _input = null;
        }

        private void Update()
        {
            BindServices();
            if (_runner is not { IsRunning: true } || _input == null)
                return;

            if (_typewriter.Tick(Time.unscaledDeltaTime, _charactersPerSecond))
                _line.text = _typewriter.Text;

            if (_typewriter.IsComplete)
                OnLineComplete();

            HandleInput(_input.Dialogue);
        }

        /// <summary>Services are registered by Boot, which can come up after this object.</summary>
        private void BindServices()
        {
            if (_input == null && Services.TryGet<IInputService>(out var input))
                _input = input;

            if (_runner == null && Services.TryGet<DialogueRunner>(out var runner))
            {
                _runner = runner;
                _runner.LineChanged += Draw;
                _runner.Ended += Close;
                if (_runner.IsRunning)
                    Draw();
            }
        }

        private void HandleInput(IDialogueActions actions)
        {
            if (actions.Skip.WasPerformedThisFrame())
            {
                CompleteLine();
                _runner!.Skip();
                return;
            }

            if (_choicesShown)
            {
                if (actions.ChooseUp.WasPressedThisFrame())
                    Select(_selected - 1);
                else if (actions.ChooseDown.WasPressedThisFrame())
                    Select(_selected + 1);
                else if (actions.Advance.WasPressedThisFrame())
                    _runner!.Choose(_selected);
                return;
            }

            if (actions.Advance.WasPressedThisFrame())
                Advance();
        }

        private void Advance()
        {
            if (IsTyping)
                CompleteLine();
            else
                _runner!.Advance();
        }

        private bool TakesHand => IsVisible && _runner is { IsRunning: true } && _input?.CurrentContext == InputContext.Dialogue;

        private void AdvanceByHand()
        {
            if (TakesHand && !_choicesShown)
                Advance();
        }

        private void ChooseByHand(int index)
        {
            if (!TakesHand || !_choicesShown)
                return;
            Select(index);
            _runner!.Choose(index);
        }

        private void Draw()
        {
            var node = _runner?.Session?.Current;
            if (node == null)
                return;

            IsVisible = true;
            _dialogue.parent.pickingMode = PickingMode.Position;
            _dialogue.AddToClassList(VisibleClass);
            SpokenText.Style(_dialogue);

            var speaker = _speakers != null ? _speakers.Find(node.SpeakerId) : null;
            var portrait = speaker != null ? speaker.GetPortrait(node.PortraitVariant) : null;
            _name.text = speaker != null ? UiText.Get(speaker.NameKey) : string.Empty;
            _dialogue.EnableInClassList(NoPortraitClass, portrait == null);
            if (portrait != null)
                _portrait.style.backgroundImage = new StyleBackground(portrait);

            _choicesShown = false;
            _choices.RemoveFromClassList(ChoicesVisibleClass);
            _marker.RemoveFromClassList(MarkerVisibleClass);

            _typewriter.Start(UiText.Get(node.LineKey));
            _line.text = _typewriter.Text;
        }

        /// <summary>Another language mid-conversation: a line already read stays complete, with the same choice.</summary>
        private void Redraw()
        {
            if (_runner is not { IsRunning: true })
                return;

            var wasComplete = IsVisible && _typewriter.IsComplete;
            var selected = _selected;
            Draw();
            if (!wasComplete)
                return;

            CompleteLine();
            if (_choicesShown)
                Select(selected);
        }

        private void CompleteLine()
        {
            _typewriter.Complete();
            _line.text = _typewriter.Text;
            OnLineComplete();
        }

        private void OnLineComplete()
        {
            var choices = _runner!.Session!.Choices;
            if (choices.Count == 0)
            {
                _marker.AddToClassList(MarkerVisibleClass);
                _markerTimer -= Time.unscaledDeltaTime;
                if (_markerTimer <= 0f)
                {
                    _markerTimer = _markerHalfPeriod;
                    _marker.ToggleInClassList(MarkerPulseClass);
                }

                return;
            }

            if (_choicesShown)
                return;

            _choicesShown = true;
            for (var i = 0; i < _choiceLabels.Count; i++)
            {
                var used = i < choices.Count;
                _choiceLabels[i].style.display = used ? DisplayStyle.Flex : DisplayStyle.None;
                _choiceLabels[i].pickingMode = used ? PickingMode.Position : PickingMode.Ignore;
                if (used)
                    _choiceLabels[i].text = UiText.Get(choices[i].TextKey);
            }

            _choices.AddToClassList(ChoicesVisibleClass);
            Select(0);
        }

        private void Select(int index)
        {
            var count = Mathf.Min(_runner!.Session!.Choices.Count, MaxChoices);
            _selected = (index + count) % count;
            for (var i = 0; i < _choiceLabels.Count; i++)
                _choiceLabels[i].EnableInClassList(SelectedClass, i == _selected);
        }

        private void Close()
        {
            IsVisible = false;
            _dialogue.parent.pickingMode = PickingMode.Ignore;
            _choicesShown = false;
            _dialogue.RemoveFromClassList(VisibleClass);
            _choices.RemoveFromClassList(ChoicesVisibleClass);
            _marker.RemoveFromClassList(MarkerVisibleClass);
        }
    }
}

#nullable enable

using System.Collections.Generic;
using System.Text;
using Aurora.Core;
using Aurora.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>
    /// HUD prompt following PlayerInteractor's current target in screen space (F1-03 spec
    /// item 4): the player's own key or button for it (F4-02) and the verb, from the String Tables. F1-05 also names the
    /// item of a PickUp, the tool a Mechanism needs and, while one runs, its whole sequence
    /// with progress — rebuilt only when that state changes, never per frame.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class InteractionPromptPanel : MonoBehaviour
    {
        [SerializeField] private PlayerInteractor _interactor = null!;

        private VisualElement _root = null!;
        private Camera? _camera;
        private VisualElement _panel = null!;
        private Label _verbLabel = null!;
        private PromptGlyph _glyph = null!;
        private VisualElement _holdTrack = null!;
        private VisualElement _holdFill = null!;

        private readonly StringBuilder _builder = new();
        private string _text = string.Empty;
        private object? _textTarget;
        private int _textSignature = int.MinValue;
        private int _textVersion = -1;
        private int _promptVersion = -1;

        private void OnEnable()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            UiScaler.Include(GetComponent<UIDocument>().panelSettings);
            _root.style.flexGrow = 1;
            _root.pickingMode = PickingMode.Ignore;

            _panel = new VisualElement
            {
                style =
                {
                    position = Position.Absolute,
                    flexDirection = FlexDirection.Row,
                    alignItems = Align.Center,
                    backgroundColor = new Color(0.106f, 0.09f, 0.078f, 0.85f), // --aurora-ink
                    paddingLeft = 8,
                    paddingRight = 8,
                    paddingTop = 4,
                    paddingBottom = 4,
                    opacity = 0f,
                    // Fade only: without a property list the transition also animated
                    // `translate`, so the prompt slid behind its target (seen in F1-05).
                    transitionProperty = new List<StylePropertyName> { new("opacity") },
                    transitionDuration = new List<TimeValue> { new(0.15f) }
                },
                pickingMode = PickingMode.Ignore
            };

            _glyph = new PromptGlyph();
            _panel.Add(_glyph);
            _promptVersion = -1;
            _verbLabel = new Label
            {
                // 24 px: uispec.md §1 minimum at 1080p (was 14 before F1-05).
                style = { color = new Color(1f, 0.89f, 0.64f), fontSize = 24, unityTextAlign = TextAnchor.MiddleLeft, marginLeft = 8 } // --aurora-light
            };
            _panel.Add(_verbLabel);

            _holdFill = new VisualElement
            {
                style =
                {
                    height = Length.Percent(100),
                    width = Length.Percent(0),
                    backgroundColor = new Color(0.722f, 0.541f, 0.243f) // --aurora-brass
                }
            };
            _holdTrack = new VisualElement
            {
                style =
                {
                    width = 40,
                    height = 4,
                    marginLeft = 6,
                    backgroundColor = new Color(0.478f, 0.361f, 0.165f), // --aurora-brass-dim
                    display = DisplayStyle.None
                }
            };
            _holdTrack.Add(_holdFill);
            _panel.Add(_holdTrack);

            _root.Add(_panel);
            UiText.Preload();
        }

        private void Update()
        {
            RefreshGlyph();
            if (PlayerController.Current != null && PlayerController.Current.HiddenIn is { } spot)
            {
                ShowHidden(spot);
                return;
            }

            var target = _interactor.CurrentTarget;
            var camera = ResolveCamera();
            // "as Component" + "!= null" (Unity's overloaded null check) rather than an "is"
            // pattern match, which would still read true for an object Destroy()'d this same
            // frame (the C# wrapper survives one frame; accessing .transform on it throws).
            var component = target as Component;
            var visible = target != null && camera != null && component != null && IsPromptAllowed();

            _panel.style.opacity = visible ? 1f : 0f;
            if (!visible)
                return;

            var current = target!;
            var text = ResolveText(current);
            if (!ReferenceEquals(_verbLabel.text, text))
                _verbLabel.text = text;

            ShowGlyph(current is not Mechanism { IsRunning: true });
            var isHold = current.Kind == InteractionKind.Hold;
            _holdTrack.style.display = isHold ? DisplayStyle.Flex : DisplayStyle.None;
            if (isHold)
                _holdFill.style.width = Length.Percent(_interactor.HoldProgress01 * 100f);

            // Unity's own documented pattern for anchoring UI Toolkit runtime elements to a
            // world Transform: viewport point -> container pixels, Y flipped for UI's
            // top-left origin, applied via style.translate (not left/top, to avoid layout
            // reflow every frame).
            var containerSize = _root.layout.size;
            var viewportPoint = camera!.WorldToViewportPoint(component!.transform.position);
            var x = viewportPoint.x * containerSize.x;
            var y = (1f - viewportPoint.y) * containerSize.y;
            _panel.style.translate = new Translate(x, y);
        }

        /// <summary>Another device or other keys: the symbol changes on the spot, and the texts that name a key are written again.</summary>
        private void RefreshGlyph()
        {
            var version = InputPrompts.Version;
            if (version == _promptVersion)
                return;
            _promptVersion = version;
            _textTarget = null;
            _glyph.Show(InputPrompts.For(RebindControl.Interact));
        }

        /// <summary>A running mechanism names its own keys; the one to interact would be in the way.</summary>
        private void ShowGlyph(bool visible) => _glyph.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        /// <summary>
        /// F3-01: inside a hiding spot the prompt says how to get out and how to hold the breath,
        /// shows the air left while holding it, and warns when an enemy can hear him breathing —
        /// the visual side of what the breath sounds tell (uispec §3.8).
        /// </summary>
        private void ShowHidden(HidingSpot spot)
        {
            var camera = ResolveCamera();
            var visible = camera != null && spot.IsFullyInside && IsPromptAllowed();
            _panel.style.opacity = visible ? 1f : 0f;
            if (!visible)
                return;

            ShowGlyph(!spot.IsHoldingBreath);
            var signature = 100000 + (spot.IsHoldingBreath ? 1 : 0) + (spot.IsStraining ? 2 : 0) + (spot.IsBreathingAudible ? 4 : 0);
            if (!ReferenceEquals(spot, _textTarget) || signature != _textSignature || _textVersion != UiText.Version)
            {
                _textTarget = spot;
                _textSignature = signature;
                _textVersion = UiText.Version;
                _builder.Clear();
                if (spot.IsHoldingBreath)
                    _builder.Append(UiText.Get(spot.IsStraining ? "ui.stealth.out_of_breath" : "interact.holding_breath"));
                else
                    _builder.Append(UiText.Get("interact.leave")).Append("  ·  ").Append(UiText.Get("interact.hold_breath"));
                if (spot.IsBreathingAudible)
                    _builder.Append('\n').Append("<b>").Append(UiText.Get("ui.stealth.breath_heard")).Append("</b>");
                _text = _builder.ToString();
                _verbLabel.text = _text;
            }

            _holdTrack.style.display = spot.IsHoldingBreath ? DisplayStyle.Flex : DisplayStyle.None;
            if (spot.IsHoldingBreath)
                _holdFill.style.width = Length.Percent(spot.Breath01 * 100f);

            var containerSize = _root.layout.size;
            var viewportPoint = camera!.WorldToViewportPoint(spot.transform.position + Vector3.up * 0.8f);
            _panel.style.translate = new Translate(viewportPoint.x * containerSize.x, (1f - viewportPoint.y) * containerSize.y);
        }

        private string ResolveText(IInteractable target)
        {
            var mechanism = target as Mechanism;
            var sequence = mechanism != null && mechanism.IsRunning ? mechanism.Sequence : null;
            var signature = sequence == null
                ? 0
                : 1 + sequence.CurrentStepIndex * 16 + sequence.CurrentStepPresses * 1024;

            if (ReferenceEquals(target, _textTarget) && signature == _textSignature && _textVersion == UiText.Version)
                return _text;

            _textTarget = target;
            _textSignature = signature;
            _textVersion = UiText.Version;
            _builder.Clear();

            if (sequence != null)
                AppendSequence(sequence);
            else
                AppendVerb(target);

            _text = _builder.ToString();
            return _text;
        }

        private void AppendVerb(IInteractable target)
        {
            var verb = UiText.Get(target.VerbKey);
            var item = target switch
            {
                PickUp pickUp => pickUp.Item,
                Mechanism mechanism => mechanism.RequiredItem,
                _ => null
            };

            _builder.Append(item != null ? UiText.Format("interact.with_item", verb, UiText.Get(item.NameKey)) : verb);
        }

        /// <summary>
        /// One symbol per press ("←  ←  ↑  E"): presses already done are faded, the
        /// next one to press is bold and underlined, the rest are plain.
        /// </summary>
        private void AppendSequence(DisassembleSequence sequence)
        {
            var first = true;
            for (var i = 0; i < sequence.StepCount; i++)
            {
                var step = sequence.GetStep(i);
                var label = step.Input == DisassembleInput.Confirm ? InputPrompts.For(RebindControl.Interact).Name : UiText.Get(StepKey(step.Input));

                for (var press = 0; press < step.Presses; press++)
                {
                    if (!first)
                        _builder.Append("  ");
                    first = false;

                    var done = i < sequence.CurrentStepIndex ||
                               (i == sequence.CurrentStepIndex && press < sequence.CurrentStepPresses);
                    var next = i == sequence.CurrentStepIndex && press == sequence.CurrentStepPresses;

                    if (done)
                        _builder.Append("<alpha=#55>").Append(label).Append("</alpha>");
                    else if (next)
                        _builder.Append("<b><u>").Append(label).Append("</u></b>");
                    else
                        _builder.Append(label);
                }
            }

            _builder.Append('\n').Append("<size=70%>").Append(UiText.Format("mechanism.cancel.hint", InputPrompts.MechanismCancel)).Append("</size>");
        }

        private static string StepKey(DisassembleInput input)
        {
            return input switch
            {
                DisassembleInput.Up => "mechanism.step.up",
                DisassembleInput.Down => "mechanism.step.down",
                DisassembleInput.Left => "mechanism.step.left",
                _ => "mechanism.step.right"
            };
        }

        private Camera? ResolveCamera()
        {
            _camera = ActiveCameraResolver.Resolve(_camera);
            return _camera;
        }

        private static bool IsPromptAllowed()
        {
            return Services.TryGet<IGameStateService>(out var gameState) &&
                   (gameState.CurrentState == GameState.Playing || gameState.CurrentState == GameState.Chase);
        }
    }
}

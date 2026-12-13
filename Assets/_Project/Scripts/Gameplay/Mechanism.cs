#nullable enable

using System;
using Aurora.Core;
using UnityEngine;
using UnityEngine.Events;

namespace Aurora.Gameplay
{
    /// <summary>
    /// Something Tomás opens/repairs/sabotages by taking it apart (F1-05 spec item 4): a
    /// panel, a grille, a wire lock. Needs an item (or none) and a short DisassembleSequence.
    ///
    /// The game never pauses while this runs (spec item 6): the input context switches to the
    /// "Mechanism" map — Tomás stands still, but the world (and any chase) keeps going. If
    /// something else takes the input context away (a transition, a cutscene), the attempt
    /// is dropped and the next Interact starts over.
    ///
    /// While running, <see cref="VerbKey"/> reports the current step's key, so the existing
    /// interaction prompt shows what to press without a dedicated UI.
    /// </summary>
    public sealed class Mechanism : MonoBehaviour, IInteractable
    {
        private static readonly string[] StepKeys =
        {
            "mechanism.step.up",
            "mechanism.step.down",
            "mechanism.step.left",
            "mechanism.step.right",
            "mechanism.step.confirm"
        };

        [SerializeField] private string _verbKey = "interact.disassemble";
        [SerializeField] private int _priority;

        [Tooltip("Item Tomás needs (usually a tool). Empty = bare hands.")]
        [SerializeField] private ItemDefinition? _requiredItem;

        [Tooltip("2-4 steps (spec). Wrong input only restarts the current step.")]
        [SerializeField] private DisassembleStep[] _steps =
        {
            new(DisassembleInput.Left, 2),
            new(DisassembleInput.Confirm)
        };

        [SerializeField] private string _flagKey = string.Empty;

        [Tooltip("Raised with Tomás's comment key when the required item is missing.")]
        [SerializeField] private GameEventString? _onThought;

        [SerializeField] private GameEvent? _onCompleted;
        [SerializeField] private UnityEvent _onOpened = new();

        [Tooltip("F1-06: runs when a loaded save has this mechanism closed again.")]
        [SerializeField] private UnityEvent _onClosed = new();

        private readonly DirectionEdgeDetector _directionEdge = new();
        private DisassembleSequence? _sequence;
        private IInputService? _input;
        private bool _opened;
        private bool _visualOpen;
        private WorldFlagBinding? _binding;
        private int _startFrame;

        public event Action<DisassembleResult>? StepSubmitted;

        public bool IsRunning { get; private set; }
        public DisassembleSequence? Sequence => _sequence;
        public ItemDefinition? RequiredItem => _requiredItem;

        /// <summary>With a flag, the flag decides (F1-06: loads can open or close it again).</summary>
        public bool IsOpen =>
            string.IsNullOrEmpty(_flagKey)
                ? _opened
                : Services.TryGet<IWorldFlagsService>(out var flags) && flags.GetFlag(_flagKey) != 0;

        public string VerbKey =>
            IsRunning && _sequence?.CurrentStep is { } step ? StepKeys[(int)step.Input] : _verbKey;

        public InteractionKind Kind => InteractionKind.Press;
        public float HoldDuration => 0f;
        public int Priority => _priority;

        public bool CanInteract(InteractionContext context) => !IsOpen;

        public void Interact(InteractionContext context)
        {
            if (IsRunning || IsOpen)
                return;

            if (_requiredItem != null)
            {
                if (!Services.TryGet<IInventoryService>(out var inventory) || !inventory.Has(_requiredItem.Id))
                {
                    _onThought?.Raise(_requiredItem.MissingCommentKey);
                    return;
                }

                // Owning the tool is enough — Tomás takes it out himself (it becomes the
                // active tool, which the HUD then shows).
                if (_requiredItem.IsTool)
                    inventory.Equip(_requiredItem);
            }

            if (!Services.TryGet<IInputService>(out var input))
                return;
            _input = input;

            _sequence ??= new DisassembleSequence(_steps);
            _sequence.Reset();
            _directionEdge.Reset();
            _startFrame = Time.frameCount;
            input.SetContext(InputContext.Mechanism);
            IsRunning = true;
        }

        private void Awake()
        {
            _binding = new WorldFlagBinding(() => _flagKey, value => ApplyOpenVisual(value != 0));
        }

        private void OnDestroy() => _binding?.Unbind();

        /// <summary>Runs the scene reactions once per real change, whoever changed the flag.</summary>
        private void ApplyOpenVisual(bool open)
        {
            if (open == _visualOpen)
                return;

            _visualOpen = open;
            if (open)
                _onOpened.Invoke();
            else
                _onClosed.Invoke();
        }

        private void Update()
        {
            if (_binding != null && !_binding.IsBound)
                _binding.TryBind();

            if (!IsRunning || _input == null || _sequence == null)
                return;

            if (_input.CurrentContext != InputContext.Mechanism)
            {
                // Someone else (a state change) took the input away: drop the attempt.
                IsRunning = false;
                return;
            }

            // The Interact press that started this must not also count as a step.
            if (Time.frameCount == _startFrame)
                return;

            var actions = _input.Mechanism;
            if (actions.Cancel.WasPressedThisFrame())
            {
                Stop();
                return;
            }

            var direction = _directionEdge.Update(actions.Direction.ReadValue<Vector2>());
            if (DisassembleSequence.FromDirection(direction) is { } directionInput && Submit(directionInput))
                return;

            if (actions.Confirm.WasPressedThisFrame())
                Submit(DisassembleInput.Confirm);
        }

        /// <summary>Returns true once the whole sequence is done.</summary>
        private bool Submit(DisassembleInput input)
        {
            var result = _sequence!.Submit(input);
            StepSubmitted?.Invoke(result);

            if (result != DisassembleResult.SequenceCompleted)
                return false;

            Complete();
            return true;
        }

        private void Complete()
        {
            Stop();
            _opened = true;

            if (!string.IsNullOrEmpty(_flagKey) && Services.TryGet<IWorldFlagsService>(out var flags))
                flags.SetFlag(_flagKey, 1);

            // Usually already applied by the flag binding; covers the no-flag case.
            ApplyOpenVisual(true);
            _onCompleted?.Raise();
        }

        private void Stop()
        {
            IsRunning = false;
            if (_input != null && _input.CurrentContext == InputContext.Mechanism)
                _input.SetContext(InputContext.Gameplay);
        }

        private void OnDisable()
        {
            if (IsRunning)
                Stop();
        }

        /// <summary>Editor tooling and tests only.</summary>
        public void Configure(ItemDefinition? requiredItem, DisassembleStep[] steps, string flagKey, GameEventString? onThought)
        {
            _requiredItem = requiredItem;
            _steps = steps;
            _flagKey = flagKey;
            _onThought = onThought;
            _sequence = null;
        }

        /// <summary>Editor tooling only: lets a builder wire scene reactions (hide a cover, etc.).</summary>
        public UnityEvent OnOpened => _onOpened;

        /// <summary>Editor tooling only.</summary>
        public UnityEvent OnClosed => _onClosed;
    }
}

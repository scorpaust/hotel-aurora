#nullable enable

using System;
using System.Collections.Generic;

namespace Aurora.Core
{
    /// <summary>
    /// Pure disassemble mini-action (F1-05 spec item 4). Relaxed timing: there is no time
    /// limit at all, so it works the same under pressure (a chase keeps running around it,
    /// spec item 6). Failing never throws away earlier steps — only the current one restarts.
    /// </summary>
    public sealed class DisassembleSequence
    {
        private readonly DisassembleStep[] _steps;

        public DisassembleSequence(IReadOnlyList<DisassembleStep> steps)
        {
            if (steps == null || steps.Count == 0)
                throw new ArgumentException("A disassemble sequence needs at least one step.", nameof(steps));

            _steps = new DisassembleStep[steps.Count];
            for (var i = 0; i < steps.Count; i++)
                _steps[i] = steps[i];
        }

        public int StepCount => _steps.Length;
        public int CurrentStepIndex { get; private set; }
        public int CurrentStepPresses { get; private set; }
        public bool IsComplete => CurrentStepIndex >= _steps.Length;
        public DisassembleStep? CurrentStep => IsComplete ? null : _steps[CurrentStepIndex];

        public DisassembleStep GetStep(int index) => _steps[index];

        public DisassembleResult Submit(DisassembleInput input)
        {
            if (IsComplete)
                return DisassembleResult.Ignored;

            var step = _steps[CurrentStepIndex];
            if (input != step.Input)
            {
                CurrentStepPresses = 0;
                return DisassembleResult.Failed;
            }

            CurrentStepPresses++;
            if (CurrentStepPresses < step.Presses)
                return DisassembleResult.Progressed;

            CurrentStepIndex++;
            CurrentStepPresses = 0;
            return IsComplete ? DisassembleResult.SequenceCompleted : DisassembleResult.StepCompleted;
        }

        public void Reset()
        {
            CurrentStepIndex = 0;
            CurrentStepPresses = 0;
        }

        public static DisassembleInput? FromDirection(CardinalDirection direction)
        {
            return direction switch
            {
                CardinalDirection.Up => DisassembleInput.Up,
                CardinalDirection.Down => DisassembleInput.Down,
                CardinalDirection.Left => DisassembleInput.Left,
                CardinalDirection.Right => DisassembleInput.Right,
                _ => null
            };
        }
    }
}

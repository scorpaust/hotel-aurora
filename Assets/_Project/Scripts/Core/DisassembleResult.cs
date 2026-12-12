#nullable enable

namespace Aurora.Core
{
    public enum DisassembleResult
    {
        /// <summary>Right input, but the current step needs more presses.</summary>
        Progressed,
        /// <summary>Right input, the current step finished and the next one starts.</summary>
        StepCompleted,
        /// <summary>Wrong input: the current step starts over (earlier steps are kept).</summary>
        Failed,
        /// <summary>The last step finished.</summary>
        SequenceCompleted,
        /// <summary>The sequence was already complete; input has no effect.</summary>
        Ignored
    }
}

#nullable enable

using System;
using UnityEngine;

namespace Aurora.Core
{
    /// <summary>
    /// One step of a disassemble sequence: an input repeated <see cref="Presses"/> times
    /// (e.g. "Left ×3" to unscrew). A wrong input only resets this step's presses.
    /// </summary>
    [Serializable]
    public struct DisassembleStep
    {
        [SerializeField] private DisassembleInput _input;
        [SerializeField, Min(1)] private int _presses;

        public DisassembleStep(DisassembleInput input, int presses = 1)
        {
            _input = input;
            _presses = presses;
        }

        public DisassembleInput Input => _input;
        public int Presses => Mathf.Max(1, _presses);
    }
}

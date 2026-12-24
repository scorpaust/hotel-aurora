#nullable enable

namespace Aurora.Core
{
    /// <summary>Turns a button into a state that is on while held, or that each press switches (F4-02, pure).</summary>
    public sealed class HoldOrToggle
    {
        private int _lastFrame = -1;
        private int _ignoredSince = -1;

        public bool IsOn { get; private set; }

        /// <summary>Reading it several times in the same frame counts the press once.</summary>
        public bool Read(bool toggles, bool isPressed, bool pressedThisFrame, int frame)
        {
            // Released at last, seen in a frame after the interruption: presses count again.
            if (_ignoredSince >= 0 && !isPressed && frame > _ignoredSince)
                _ignoredSince = -1;

            if (!toggles)
            {
                IsOn = isPressed;
            }
            else if (_ignoredSince >= 0)
            {
                return IsOn;
            }
            else if (pressedThisFrame && frame != _lastFrame)
            {
                IsOn = !IsOn;
            }

            _lastFrame = frame;
            return IsOn;
        }

        /// <summary>
        /// The controls were off for a moment (a menu, a door). A button still down reads as a new press when
        /// they come back, though the player pressed it for something else: it must be let go first.
        /// </summary>
        public void IgnoreUntilReleased(int frame) => _ignoredSince = frame;

        public void Release() => IsOn = false;
    }
}

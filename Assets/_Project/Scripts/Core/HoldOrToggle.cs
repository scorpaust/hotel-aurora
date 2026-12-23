#nullable enable

namespace Aurora.Core
{
    /// <summary>Turns a button into a state that is on while held, or that each press switches (F4-02, pure).</summary>
    public sealed class HoldOrToggle
    {
        private int _lastFrame = -1;

        public bool IsOn { get; private set; }

        /// <summary>Reading it several times in the same frame counts the press once.</summary>
        public bool Read(bool toggles, bool isPressed, bool pressedThisFrame, int frame)
        {
            if (!toggles)
            {
                IsOn = isPressed;
            }
            else if (pressedThisFrame && frame != _lastFrame)
            {
                IsOn = !IsOn;
            }

            _lastFrame = frame;
            return IsOn;
        }

        public void Release() => IsOn = false;
    }
}

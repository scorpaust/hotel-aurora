#nullable enable

namespace Aurora.Gameplay
{
    /// <summary>
    /// When CallBeatriz is answered (F2-02 spec item 2): a cooldown between calls, and a plainer
    /// hint from the third call in the same room on. Changing rooms starts the count again.
    /// </summary>
    public sealed class HintCalls
    {
        public const int CallsUntilExplicit = 3;

        private readonly float _cooldownSeconds;
        private float _remaining;
        private string _roomId = string.Empty;
        private int _calls;

        public HintCalls(float cooldownSeconds)
        {
            _cooldownSeconds = cooldownSeconds;
        }

        public bool IsReady => _remaining <= 0f;

        public void Tick(float deltaTime)
        {
            if (_remaining > 0f)
                _remaining -= deltaTime;
        }

        /// <summary>False while cooling down. Otherwise counts the call and says whether the hint should be explicit.</summary>
        public bool TryCall(string roomId, out bool isExplicit)
        {
            isExplicit = false;
            if (!IsReady)
                return false;

            if (roomId != _roomId)
            {
                _roomId = roomId;
                _calls = 0;
            }

            _calls++;
            _remaining = _cooldownSeconds;
            isExplicit = _calls >= CallsUntilExplicit;
            return true;
        }
    }
}

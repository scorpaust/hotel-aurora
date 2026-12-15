#nullable enable

using System.Collections.Generic;

namespace Aurora.Narrative
{
    /// <summary>
    /// Balloons waiting their turn: highest priority first, oldest first within the same
    /// priority. A more important line replaces the one on screen. Lines that waited too long
    /// are dropped, since a comment about a room makes no sense in the next one. Registered in
    /// Services by NarrativeBootstrap; AmbientBubblePanel ticks and draws it.
    /// </summary>
    public sealed class AmbientLineQueue
    {
        public const float MaxWaitSeconds = 8f;

        private readonly List<(AmbientLine line, float waited)> _waiting = new();
        private float _remaining;

        public AmbientLine? Current { get; private set; }
        public int WaitingCount => _waiting.Count;

        /// <summary>Increases every time a line starts, so the UI can tell a repeated line from the same one.</summary>
        public int StartedCount { get; private set; }

        public void Enqueue(AmbientLine line)
        {
            if (string.IsNullOrEmpty(line.LineKey))
                return;

            if (Current is { } current)
            {
                // Pressing the same button repeatedly must not pile up the same comment.
                if (IsSame(current, line))
                {
                    _remaining = line.Duration;
                    return;
                }

                if (line.Priority <= current.Priority)
                {
                    foreach (var (waiting, _) in _waiting)
                    {
                        if (IsSame(waiting, line))
                            return;
                    }

                    _waiting.Add((line, 0f));
                    return;
                }
            }

            Start(line);
        }

        public void Tick(float deltaTime)
        {
            for (var i = _waiting.Count - 1; i >= 0; i--)
            {
                var (line, waited) = _waiting[i];
                waited += deltaTime;
                if (waited > MaxWaitSeconds)
                    _waiting.RemoveAt(i);
                else
                    _waiting[i] = (line, waited);
            }

            if (Current == null)
                return;

            _remaining -= deltaTime;
            if (_remaining > 0f)
                return;

            Current = null;
            StartNext();
        }

        public void Clear()
        {
            _waiting.Clear();
            Current = null;
        }

        private void StartNext()
        {
            var best = -1;
            for (var i = 0; i < _waiting.Count; i++)
            {
                if (best < 0 || _waiting[i].line.Priority > _waiting[best].line.Priority)
                    best = i;
            }

            if (best < 0)
                return;

            var next = _waiting[best].line;
            _waiting.RemoveAt(best);
            Start(next);
        }

        private void Start(AmbientLine line)
        {
            Current = line;
            _remaining = line.Duration;
            StartedCount++;
        }

        private static bool IsSame(AmbientLine a, AmbientLine b) =>
            a.LineKey == b.LineKey && a.SpeakerId == b.SpeakerId;
    }
}

#nullable enable

namespace Aurora.Core
{
    /// <summary>What a slot list needs to show without loading the slot (F4-01 / debug menu).</summary>
    public sealed class SaveSummary
    {
        public SaveSummary(int slot, string timestampUtc, string roomId, float playTimeSeconds)
        {
            Slot = slot;
            TimestampUtc = timestampUtc;
            RoomId = roomId;
            PlayTimeSeconds = playTimeSeconds;
        }

        public int Slot { get; }
        public string TimestampUtc { get; }
        public string RoomId { get; }
        public float PlayTimeSeconds { get; }
    }
}

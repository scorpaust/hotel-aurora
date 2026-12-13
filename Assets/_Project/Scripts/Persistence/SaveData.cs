#nullable enable

using System.Collections.Generic;

namespace Aurora.Persistence
{
    /// <summary>
    /// One save slot (codespec.md §7). Only ids and plain values — never asset references.
    /// Bump <see cref="CurrentVersion"/> and add a step to <see cref="SaveMigrator"/> whenever
    /// the shape changes.
    /// </summary>
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int SaveVersion { get; set; } = CurrentVersion;
        public int Slot { get; set; }
        public string TimestampUtc { get; set; } = string.Empty;

        // Where to come back to: the checkpoint's scene/room/spawn.
        public string SceneName { get; set; } = string.Empty;
        public string RoomId { get; set; } = string.Empty;
        public string SpawnId { get; set; } = string.Empty;

        public List<string> InventoryItems { get; set; } = new();
        public string ActiveToolId { get; set; } = string.Empty;
        public List<string> Memories { get; set; } = new();
        public Dictionary<string, int> Flags { get; set; } = new();

        /// <summary>Beatriz's position (x, y) once she exists (F2-02); null until then.</summary>
        public float[]? BeatrizPosition { get; set; }

        public float PlayTimeSeconds { get; set; }
    }
}

#nullable enable

namespace Aurora.Persistence
{
    public enum LoadOutcome
    {
        Loaded,
        /// <summary>The main file was unreadable; the backup was used instead.</summary>
        RecoveredFromBackup,
        /// <summary>Nothing saved in this slot.</summary>
        Empty,
        /// <summary>Main file and backup both unreadable: treated as an empty slot (warned, no crash).</summary>
        Corrupted
    }
}

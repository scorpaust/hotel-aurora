#nullable enable

namespace Aurora.Persistence
{
    /// <summary>
    /// Raw text storage under one folder. Writes are atomic and keep the previous version as a
    /// backup, so a crash mid-write or a corrupted file never loses more than the last save.
    /// Synchronous on purpose: SaveService decides on which thread to call it.
    /// </summary>
    public interface ISaveStorage
    {
        bool Exists(string fileName);
        bool TryRead(string fileName, out string text);
        bool TryReadBackup(string fileName, out string text);
        void Write(string fileName, string text);
        void Delete(string fileName);
    }
}

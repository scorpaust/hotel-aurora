#nullable enable

namespace Aurora.Persistence
{
    /// <summary>
    /// Slot files on top of an ISaveStorage (F1-06 spec item 7): read errors fall back to the
    /// backup, then to an empty slot — never an exception. Pure and synchronous, so EditMode
    /// tests drive it directly against a temporary folder.
    /// </summary>
    public sealed class SaveSlotStore
    {
        public const int SlotCount = 3;
        public const string SettingsFileName = "settings.json";

        private readonly ISaveStorage _storage;

        public SaveSlotStore(ISaveStorage storage)
        {
            _storage = storage;
        }

        public static string FileNameOf(int slot) => $"slot{slot}.json";

        public bool HasSave(int slot) => _storage.Exists(FileNameOf(slot));

        public void Save(SaveData data)
        {
            _storage.Write(FileNameOf(data.Slot), SaveSerializer.ToJson(data));
        }

        public LoadOutcome Load(int slot, out SaveData data)
        {
            var fileName = FileNameOf(slot);
            data = null!;

            if (_storage.TryRead(fileName, out var text) && SaveSerializer.TryReadSave(text, out data))
                return LoadOutcome.Loaded;

            if (_storage.TryReadBackup(fileName, out var backup) && SaveSerializer.TryReadSave(backup, out data))
                return LoadOutcome.RecoveredFromBackup;

            return _storage.Exists(fileName) ? LoadOutcome.Corrupted : LoadOutcome.Empty;
        }

        public void Delete(int slot) => _storage.Delete(FileNameOf(slot));

        public void SaveSettings(SettingsData settings) =>
            _storage.Write(SettingsFileName, SaveSerializer.ToJson(settings));

        public SettingsData LoadSettings()
        {
            if (_storage.TryRead(SettingsFileName, out var text) && SaveSerializer.TryReadSettings(text, out var settings))
                return settings;
            if (_storage.TryReadBackup(SettingsFileName, out var backup) && SaveSerializer.TryReadSettings(backup, out settings))
                return settings;
            return new SettingsData();
        }
    }
}

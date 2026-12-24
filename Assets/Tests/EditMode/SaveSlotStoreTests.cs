#nullable enable

using System.IO;
using Aurora.Persistence;
using NUnit.Framework;

namespace Aurora.Tests.EditMode
{
    // F1-06: atomic writes with a backup, and "corrupted file recovers from .bak".
    public class SaveSlotStoreTests
    {
        private string _root = string.Empty;
        private FileSaveStorage _storage = null!;
        private SaveSlotStore _store = null!;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "AuroraSaveTests_" + System.Guid.NewGuid().ToString("N"));
            _storage = new FileSaveStorage(_root);
            _store = new SaveSlotStore(_storage);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root))
                Directory.Delete(_root, recursive: true);
        }

        private static SaveData Data(int slot, string room) => new() { Slot = slot, RoomId = room, SpawnId = "Spawn" };

        [Test]
        public void EmptySlot_LoadsAsEmpty()
        {
            Assert.AreEqual(LoadOutcome.Empty, _store.Load(1, out _));
            Assert.IsFalse(_store.HasSave(1));
        }

        [Test]
        public void Save_ThenLoad_ReturnsTheSameData()
        {
            _store.Save(Data(1, "RoomA"));

            Assert.AreEqual(LoadOutcome.Loaded, _store.Load(1, out var read));
            Assert.AreEqual("RoomA", read.RoomId);
            Assert.IsTrue(_store.HasSave(1));
        }

        [Test]
        public void SecondSave_KeepsThePreviousOneAsBackup_AndLeavesNoTempFile()
        {
            _store.Save(Data(1, "RoomA"));
            _store.Save(Data(1, "RoomB"));

            var main = _storage.PathOf(SaveSlotStore.FileNameOf(1));
            Assert.IsTrue(File.Exists(main + ".bak"));
            Assert.IsFalse(File.Exists(main + ".tmp"));
            StringAssert.Contains("RoomA", File.ReadAllText(main + ".bak"));
            StringAssert.Contains("RoomB", File.ReadAllText(main));
        }

        [Test]
        public void CorruptedFile_RecoversFromBackup()
        {
            _store.Save(Data(1, "RoomA"));
            _store.Save(Data(1, "RoomB"));
            File.WriteAllText(_storage.PathOf(SaveSlotStore.FileNameOf(1)), "{ corrupted");

            Assert.AreEqual(LoadOutcome.RecoveredFromBackup, _store.Load(1, out var read));
            Assert.AreEqual("RoomA", read.RoomId);
        }

        [Test]
        public void CorruptedFileAndBackup_IsReportedAsCorrupted_WithoutThrowing()
        {
            _store.Save(Data(1, "RoomA"));
            _store.Save(Data(1, "RoomB"));
            var main = _storage.PathOf(SaveSlotStore.FileNameOf(1));
            File.WriteAllText(main, "garbage");
            File.WriteAllText(main + ".bak", "garbage");

            Assert.AreEqual(LoadOutcome.Corrupted, _store.Load(1, out _));
        }

        [Test]
        public void Slots_AreIndependent_AndDeleteRemovesBackupToo()
        {
            _store.Save(Data(1, "RoomA"));
            _store.Save(Data(1, "RoomA2"));
            _store.Save(Data(2, "RoomB"));

            _store.Delete(1);

            Assert.AreEqual(LoadOutcome.Empty, _store.Load(1, out _));
            Assert.IsFalse(File.Exists(_storage.PathOf(SaveSlotStore.FileNameOf(1)) + ".bak"));
            Assert.AreEqual(LoadOutcome.Loaded, _store.Load(2, out var other));
            Assert.AreEqual("RoomB", other.RoomId);
        }

        [Test]
        public void Settings_LiveInTheirOwnFile_AndDefaultWhenMissing()
        {
            Assert.IsEmpty(_store.LoadSettings().LocaleCode, "not chosen yet: follow the system");

            _store.SaveSettings(new SettingsData { LocaleCode = "en", MasterVolume = 0.4f, MusicVolume = 0.3f, SfxVolume = 0.2f, AmbienceVolume = 0.1f });
            _store.Delete(1);

            var read = _store.LoadSettings();
            Assert.AreEqual("en", read.LocaleCode);
            Assert.AreEqual(0.4f, read.MasterVolume, 0.0001f);
            Assert.AreEqual(0.3f, read.MusicVolume, 0.0001f);
            Assert.AreEqual(0.2f, read.SfxVolume, 0.0001f);
            Assert.AreEqual(0.1f, read.AmbienceVolume, 0.0001f);
        }
    }
}

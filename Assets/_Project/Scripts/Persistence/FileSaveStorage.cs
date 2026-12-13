#nullable enable

using System;
using System.IO;

namespace Aurora.Persistence
{
    /// <summary>
    /// File-based ISaveStorage (F1-06 spec item 3): writes a temporary file, then swaps it in
    /// with File.Replace (atomic on NTFS) keeping the old file as "&lt;name&gt;.bak". On the Web
    /// the same code runs over persistentDataPath, which is an IndexedDB-backed in-memory file
    /// system there; see WebSaveSync for flushing it.
    /// </summary>
    public sealed class FileSaveStorage : ISaveStorage
    {
        private const string TempSuffix = ".tmp";
        private const string BackupSuffix = ".bak";

        private readonly string _root;

        public FileSaveStorage(string root)
        {
            _root = root;
            Directory.CreateDirectory(_root);
        }

        public string PathOf(string fileName) => Path.Combine(_root, fileName);

        public bool Exists(string fileName) => File.Exists(PathOf(fileName)) || File.Exists(PathOf(fileName) + BackupSuffix);

        public bool TryRead(string fileName, out string text) => TryReadFile(PathOf(fileName), out text);

        public bool TryReadBackup(string fileName, out string text) => TryReadFile(PathOf(fileName) + BackupSuffix, out text);

        public void Write(string fileName, string text)
        {
            var target = PathOf(fileName);
            var temp = target + TempSuffix;
            var backup = target + BackupSuffix;

            File.WriteAllText(temp, text);

            if (!File.Exists(target))
            {
                File.Move(temp, target);
                return;
            }

            try
            {
                File.Replace(temp, target, backup, ignoreMetadataErrors: true);
            }
            catch (Exception e) when (e is PlatformNotSupportedException || e is IOException)
            {
                // Fallback where File.Replace is unavailable (e.g. the browser's virtual FS):
                // keep the old file as backup, then move the new one in.
                File.Copy(target, backup, overwrite: true);
                File.Delete(target);
                File.Move(temp, target);
            }
        }

        public void Delete(string fileName)
        {
            var target = PathOf(fileName);
            foreach (var path in new[] { target, target + BackupSuffix, target + TempSuffix })
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
        }

        private static bool TryReadFile(string path, out string text)
        {
            text = string.Empty;
            if (!File.Exists(path))
                return false;

            try
            {
                text = File.ReadAllText(path);
                return true;
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }
    }
}

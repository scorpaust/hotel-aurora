#nullable enable

#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Aurora.Persistence
{
    /// <summary>
    /// On the Web, persistentDataPath is Emscripten's IDBFS: file calls change an in-memory copy
    /// and IndexedDB only gets it on FS.syncfs. This asks for that flush right after a save so
    /// closing the tab immediately does not lose it (F1-06 spec item 4). No-op everywhere else.
    ///
    /// This is the one documented exception to rules.md's "no synchronous System.IO on the Web":
    /// the IDBFS calls are memory operations on the main thread (no threads, no blocking disk),
    /// isolated to FileSaveStorage + this flush, as agreed with the user for F1-06.
    /// </summary>
    public static class WebSaveSync
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void AuroraSyncPersistentData();
#endif

        public static void Flush()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            AuroraSyncPersistentData();
#endif
        }
    }
}

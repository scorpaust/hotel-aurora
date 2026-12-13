// F1-06: flush the IDBFS-backed persistentDataPath to IndexedDB right after a save.
mergeInto(LibraryManager.library, {
  AuroraSyncPersistentData: function () {
    if (typeof FS === "undefined" || !FS.syncfs) {
      return;
    }
    FS.syncfs(false, function (err) {
      if (err) {
        console.warn("[Aurora] Save sync to IndexedDB failed:", err);
      }
    });
  }
});

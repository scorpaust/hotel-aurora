#nullable enable

using System;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace Aurora.UI
{
    /// <summary>
    /// Minimal key -> text lookup over the "Gameplay" String Table (brought forward from F2-04
    /// so the F1-05 UI is readable). The table is loaded asynchronously once and then read
    /// synchronously — no WaitForCompletion, which the Web build does not support. Until it has
    /// loaded (first frames) or when a key has no entry, the key itself is returned, so nothing
    /// ever shows the package's "No translation found" text. F2-04 replaces this with the real
    /// ILocalizationService (EN, locale switching, preloading in Boot).
    /// </summary>
    public static class UiText
    {
        private const string TableName = "Gameplay";

        private static StringTable? _table;
        private static bool _loading;

        /// <summary>Raised once the table is available, so panels that already drew keys can redraw.</summary>
        public static event Action? Loaded;

        public static bool IsLoaded => _table != null;

        public static void Preload()
        {
            if (_table != null || _loading)
                return;

            _loading = true;
            var operation = LocalizationSettings.StringDatabase.GetTableAsync(TableName);
            operation.Completed += handle =>
            {
                _loading = false;
                _table = handle.Result;
                if (_table != null)
                    Loaded?.Invoke();
            };
        }

        public static string Get(string key)
        {
            if (string.IsNullOrEmpty(key))
                return string.Empty;

            if (_table == null)
            {
                Preload();
                return key;
            }

            var entry = _table.GetEntry(key);
            return entry != null && !string.IsNullOrEmpty(entry.Value) ? entry.GetLocalizedString() : key;
        }

        // Domain reload is disabled in this project: statics survive between Play sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _table = null;
            _loading = false;
            Loaded = null;
        }
    }
}

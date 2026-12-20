#nullable enable

using System;
using Aurora.Core;
using UnityEngine;

namespace Aurora.UI
{
    /// <summary>
    /// Shorthand for the panels over the one LocalizationService (F2-04). Until the texts have
    /// loaded (only when playing a scene straight from the Editor), or when a key has no entry, the
    /// key itself is returned; Loaded then tells the panels to redraw.
    /// </summary>
    public static class UiText
    {
        private static LocalizationService? _service;

        public static LocalizationService Service => _service ??= new LocalizationService();

        /// <summary>Raised when the texts are available and every time the language changes.</summary>
        public static event Action? Loaded
        {
            add => Service.Changed += value;
            remove => Service.Changed -= value;
        }

        public static int Version => Service.Version;

        internal static string SavedLocale =>
            Services.TryGet<ISettingsService>(out var settings) ? settings.LocaleCode : string.Empty;

        /// <summary>For scenes and tests without Boot; otherwise LocalizationBootstrap has already started it.</summary>
        public static void Preload()
        {
            if (Service.Version == 0)
                Service.Start(SavedLocale);
        }

        public static string Get(string key) => Service.Get(key);

        public static string Format(string key, params object[] arguments) => Service.Format(key, arguments);

        // Domain reload is disabled in this project: statics survive between Play sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _service = null;
    }
}

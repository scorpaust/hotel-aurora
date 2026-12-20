#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Aurora.Core;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Aurora.UI
{
    /// <summary>
    /// ILocalizationService over the Localization package (F2-04). Loads every String Table of the
    /// language asynchronously and then reads them synchronously — no WaitForCompletion, which the
    /// Web does not support. The source language is loaded underneath, so a text still missing in
    /// English shows in Portuguese instead of as a key.
    /// </summary>
    public sealed class LocalizationService : ILocalizationService
    {
        public const string SourceLocale = "pt-PT";

        /// <summary>One table per domain, and one Dialogue_ table per wing.</summary>
        public static readonly IReadOnlyList<string> TableNames = new[]
        {
            "UI", "Items", "Memories", "GuestBook", "Hints", "Dialogue_Common", "Dialogue_Sandbox"
        };

        private Dictionary<string, StringTableEntry> _entries = new();
        private string[] _locales = { SourceLocale };
        private string? _requested;
        private int _requestId;

        public string LocaleCode { get; private set; } = string.Empty;
        public IReadOnlyList<string> AvailableLocales => _locales;
        public bool IsReady { get; private set; }

        /// <summary>Goes up with every change, for panels that only redraw when something differs.</summary>
        public int Version { get; private set; }

        public event Action? Changed;

        public string Get(string key)
        {
            if (string.IsNullOrEmpty(key))
                return string.Empty;
            return _entries.TryGetValue(key, out var entry) ? entry.GetLocalizedString() : key;
        }

        public string Format(string key, params object[] arguments) =>
            _entries.TryGetValue(key, out var entry) ? entry.GetLocalizedString(arguments) : key;

        /// <summary>First load: the saved language, or the system's if that is empty.</summary>
        public void Start(string savedCode)
        {
            if (_requested != savedCode)
                _ = LoadAsync(savedCode);
        }

        public async Awaitable SetLocaleAsync(string code)
        {
            if (Services.TryGet<ISettingsService>(out var settings))
                settings.SetLocaleCode(code);
            await LoadAsync(code);
        }

        private async Awaitable LoadAsync(string code)
        {
            _requested = code;
            var request = ++_requestId;
            IsReady = false;
            try
            {
                await WaitFor(LocalizationSettings.InitializationOperation);
                var locales = LocalizationSettings.AvailableLocales;
                _locales = locales.Locales.Select(l => l.Identifier.Code).ToArray();
                var chosen = LocaleChooser.Choose(code, SystemLanguages(), _locales, SourceLocale);

                var entries = new Dictionary<string, StringTableEntry>();
                foreach (var localeCode in new[] { SourceLocale, chosen }.Distinct())
                {
                    var locale = locales.GetLocale(localeCode);
                    var loading = TableNames.Select(t => LocalizationSettings.StringDatabase.GetTableAsync(t, locale)).ToArray();
                    foreach (var operation in loading)
                    {
                        await WaitFor(operation);
                        if (operation.Result != null)
                            AddTo(entries, operation.Result);
                    }
                }

                if (request != _requestId)
                    return; // another language was asked for meanwhile

                LocalizationSettings.SelectedLocale = locales.GetLocale(chosen);
                _entries = entries;
                LocaleCode = chosen;
            }
            catch (Exception e)
            {
                Debug.LogError($"[LocalizationService] Could not load the texts: {e}");
                if (request != _requestId)
                    return;
            }

            IsReady = true;
            Version++;
            Changed?.Invoke();
        }

        private static void AddTo(Dictionary<string, StringTableEntry> entries, StringTable table)
        {
            foreach (var entry in table.Values)
            {
                if (!string.IsNullOrEmpty(entry.Value))
                    entries[entry.Key] = entry;
            }
        }

        /// <summary>Not handle.Task: Addressables does not support it on the Web.</summary>
        private static async Awaitable WaitFor<T>(AsyncOperationHandle<T> operation)
        {
            while (!operation.IsDone)
                await Awaitable.NextFrameAsync();
        }

        private static IEnumerable<string> SystemLanguages()
        {
            // In the browser only systemLanguage follows navigator.language; .NET's culture does not.
            if (Application.platform != RuntimePlatform.WebGLPlayer)
                yield return CultureInfo.CurrentUICulture.Name;

            yield return Application.systemLanguage switch
            {
                SystemLanguage.Portuguese => "pt",
                SystemLanguage.English => "en",
                _ => string.Empty
            };
        }
    }
}

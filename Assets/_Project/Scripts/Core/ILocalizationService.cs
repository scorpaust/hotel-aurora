#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aurora.Core
{
    /// <summary>
    /// The game's texts in the player's language (F2-04). Lookups are synchronous: everything is
    /// loaded before the main menu, and again when the language changes.
    /// </summary>
    public interface ILocalizationService
    {
        /// <summary>Code of the language on screen ("pt-PT", "en"); empty until the first load.</summary>
        string LocaleCode { get; }

        IReadOnlyList<string> AvailableLocales { get; }

        /// <summary>False while a language is loading. Also true if loading failed, so nobody waits forever.</summary>
        bool IsReady { get; }

        /// <summary>The texts changed (first load or another language): redraw whatever is on screen.</summary>
        event Action? Changed;

        /// <summary>The text of a key, or the key itself if there is none.</summary>
        string Get(string key);

        /// <summary>A text with {0}, {1}… filled in, in the order each language wants them.</summary>
        string Format(string key, params object[] arguments);

        /// <summary>The player's choice: switches now and remembers it for the next start.</summary>
        Awaitable SetLocaleAsync(string code);
    }
}
